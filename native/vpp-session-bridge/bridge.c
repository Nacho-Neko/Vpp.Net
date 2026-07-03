/*
 * Zephyr vpp-session-bridge: VPP VCL (TCP 已终结) -> .NET SessionHost (Unix socket).
 *
 * Build: make -C backend/native/vpp-session-bridge
 * Mock:  ./vpp-session-bridge --mock --socket /run/zephyr/session-bridge.sock
 * VCL:   VCL_CONFIG=/etc/vpp/vcl.conf ./vpp-session-bridge --listen 0.0.0.0:10808 ...
 */

#define _GNU_SOURCE
#include "protocol.h"

#include <arpa/inet.h>
#include <errno.h>
#include <fcntl.h>
#include <netinet/in.h>
#include <poll.h>
#include <pthread.h>
#include <signal.h>
#include <stdbool.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <sys/socket.h>
#include <sys/un.h>
#include <unistd.h>

#ifndef ZSB_BUILD_MOCK
#include <vcl/vppcom.h>
#endif

typedef struct
{
  int dotnet_fd;
  char socket_path[108];
  char listen_addr[64];
  uint16_t listen_port;
  int mock_mode;
  volatile int stop;
  uint64_t next_session_id;
#ifndef ZSB_BUILD_MOCK
  uint32_t listen_sh;
  uint32_t epoll_sh;
#endif
} bridge_state_t;

static bridge_state_t g_bridge;

static int
write_all (int fd, const void *buf, size_t len)
{
  const uint8_t *p = buf;
  size_t left = len;
  while (left > 0)
    {
      ssize_t n = write (fd, p, left);
      if (n < 0)
	{
	  if (errno == EINTR)
	    continue;
	  return -1;
	}
      if (n == 0)
	return -1;
      p += n;
      left -= (size_t) n;
    }
  return 0;
}

static int
read_all (int fd, void *buf, size_t len)
{
  uint8_t *p = buf;
  size_t left = len;
  while (left > 0)
    {
      ssize_t n = read (fd, p, left);
      if (n < 0)
	{
	  if (errno == EINTR)
	    continue;
	  return -1;
	}
      if (n == 0)
	return -1;
      p += n;
      left -= (size_t) n;
    }
  return 0;
}

static int
send_frame (int fd, zsb_msg_type_t type, const void *payload, uint32_t payload_len,
	    uint16_t flags)
{
  zsb_header_t hdr = {
    .magic = htonl (ZSB_MAGIC),
    .version = ZSB_VERSION,
    .type = (uint8_t) type,
    .flags = htons (flags),
    .payload_len = htonl (payload_len),
  };
  if (write_all (fd, &hdr, sizeof (hdr)) < 0)
    return -1;
  if (payload_len > 0 && write_all (fd, payload, payload_len) < 0)
    return -1;
  return 0;
}

static int
recv_frame (int fd, zsb_header_t *hdr, uint8_t *payload, size_t payload_cap)
{
  if (read_all (fd, hdr, sizeof (*hdr)) < 0)
    return -1;
  if (ntohl (hdr->magic) != ZSB_MAGIC || hdr->version != ZSB_VERSION)
    return -1;
  uint32_t len = ntohl (hdr->payload_len);
  if (len > ZSB_MAX_PAYLOAD || len > payload_cap)
    return -1;
  if (len > 0 && read_all (fd, payload, len) < 0)
    return -1;
  return (int) len;
}

static int
unix_listen (const char *path)
{
  unlink (path);
  int fd = socket (AF_UNIX, SOCK_STREAM, 0);
  if (fd < 0)
    return -1;
  struct sockaddr_un addr = { 0 };
  addr.sun_family = AF_UNIX;
  strncpy (addr.sun_path, path, sizeof (addr.sun_path) - 1);
  if (bind (fd, (struct sockaddr *) &addr, sizeof (addr)) < 0)
    {
      close (fd);
      return -1;
    }
  if (listen (fd, 1) < 0)
    {
      close (fd);
      return -1;
    }
  return fd;
}

#ifndef ZSB_BUILD_MOCK
static void
fill_opened (zsb_session_opened_t *o, uint64_t sid, uint32_t vpp_sh,
	     const uint8_t client_ip[4], uint16_t client_port,
	     const uint8_t local_ip[4], uint16_t local_port, uint32_t flags,
	     const uint8_t orig_ip[4], uint16_t orig_port)
{
  memset (o, 0, sizeof (*o));
  o->session_id = htobe64 (sid);
  o->vpp_session_handle = htonl (vpp_sh);
  memcpy (o->client_ip, client_ip, 4);
  o->client_port = htons (client_port);
  memcpy (o->local_ip, local_ip, 4);
  o->local_port = htons (local_port);
  o->open_flags = htonl (flags);
  if (flags & 1u)
    {
      memcpy (o->original_ip, orig_ip, 4);
      o->original_port = htons (orig_port);
    }
}
#endif

static int
handle_dotnet_write (const uint8_t *payload, int payload_len)
{
  if (payload_len < 8)
    return -1;
  uint64_t sid;
  memcpy (&sid, payload, 8);
  sid = be64toh (sid);
  const uint8_t *data = payload + 8;
  uint32_t data_len = (uint32_t) (payload_len - 8);

  if (g_bridge.mock_mode)
    {
      uint8_t out[8 + 65536];
      if (data_len + 8 > sizeof (out))
	return -1;
      memcpy (out, payload, 8);
      memcpy (out + 8, data, data_len);
      return send_frame (g_bridge.dotnet_fd, ZSB_MSG_SESSION_DATA, out, 8 + data_len,
			 0);
    }

#ifndef ZSB_BUILD_MOCK
  uint32_t sh = (uint32_t) sid;
  int rv = vppcom_session_write (sh, (void *) data, data_len);
  if (rv < 0)
    return -1;
#else
  (void) sid;
  (void) data;
  (void) data_len;
#endif
  return 0;
}

#ifndef ZSB_BUILD_MOCK
static int
vcl_send_opened (uint32_t sh, vppcom_endpt_t *client, vppcom_endpt_t *local,
		 vppcom_endpt_t *orig, int has_orig)
{
  zsb_session_opened_t o;
  uint32_t flags = has_orig ? 1u : 0u;
  uint8_t zero_ip[4] = { 0 };
  fill_opened (&o, sh, sh, client->ip, client->port, local->ip, local->port, flags,
	       has_orig ? orig->ip : zero_ip, has_orig ? orig->port : 0);
  return send_frame (g_bridge.dotnet_fd, ZSB_MSG_SESSION_OPENED, &o, sizeof (o), 0);
}

static int
vcl_send_data (uint32_t sh, const uint8_t *data, uint32_t len)
{
  uint8_t hdr[8];
  uint64_t sid = htobe64 (sh);
  memcpy (hdr, &sid, 8);
  zsb_header_t fh = {
    .magic = htonl (ZSB_MAGIC),
    .version = ZSB_VERSION,
    .type = ZSB_MSG_SESSION_DATA,
    .flags = 0,
    .payload_len = htonl (8 + len),
  };
  if (write_all (g_bridge.dotnet_fd, &fh, sizeof (fh)) < 0)
    return -1;
  if (write_all (g_bridge.dotnet_fd, hdr, 8) < 0)
    return -1;
  if (len > 0 && write_all (g_bridge.dotnet_fd, data, len) < 0)
    return -1;
  return 0;
}

static void
vcl_send_closed (uint32_t sh, uint32_t reason)
{
  uint8_t payload[12];
  uint64_t sid = htobe64 (sh);
  uint32_t r = htonl (reason);
  memcpy (payload, &sid, 8);
  memcpy (payload + 8, &r, 4);
  send_frame (g_bridge.dotnet_fd, ZSB_MSG_SESSION_CLOSED, payload, sizeof (payload),
	      0);
}

static int
parse_listen (const char *spec, struct in_addr *ip, uint16_t *port)
{
  char buf[64];
  strncpy (buf, spec, sizeof (buf) - 1);
  char *colon = strrchr (buf, ':');
  if (!colon)
    return -1;
  *colon = 0;
  if (inet_pton (AF_INET, buf, ip) != 1)
    return -1;
  *port = (uint16_t) atoi (colon + 1);
  return 0;
}

static int
vcl_start_listener (void)
{
  struct in_addr ip;
  if (parse_listen (g_bridge.listen_addr, &ip, &g_bridge.listen_port) < 0)
    return -1;

  if (vppcom_app_create ("zephyr.session.bridge") < 0)
    return -1;

  g_bridge.listen_sh = (uint32_t) vppcom_session_create (VPPCOM_PROTO_TCP, 1);
  if (g_bridge.listen_sh == (uint32_t) ~0)
    return -1;

  vppcom_endpt_t ep = { 0 };
  ep.is_ip4 = VPPCOM_IS_IP4;
  ep.ip = (uint8_t *) &ip;
  ep.port = g_bridge.listen_port;
  if (vppcom_session_bind (g_bridge.listen_sh, &ep) < 0)
    return -1;
  if (vppcom_session_listen (g_bridge.listen_sh, 32) < 0)
    return -1;

  g_bridge.epoll_sh = (uint32_t) vppcom_epoll_create ();
  struct epoll_event ev = { 0 };
  ev.events = EPOLLIN;
  ev.data.u32 = g_bridge.listen_sh;
  if (vppcom_epoll_ctl (g_bridge.epoll_sh, EPOLL_CTL_ADD, g_bridge.listen_sh, &ev) <
      0)
    return -1;
  return 0;
}

static void *
vcl_worker (void *arg)
{
  (void) arg;
  struct epoll_event events[32];
  uint8_t buf[65536];

  while (!g_bridge.stop && g_bridge.dotnet_fd >= 0)
    {
      int n = vppcom_epoll_wait (g_bridge.epoll_sh, events, 32, 0.05);
      if (n < 0)
	continue;
      for (int i = 0; i < n; i++)
	{
	  uint32_t sh = events[i].data.u32;
	  if (sh == g_bridge.listen_sh)
	    {
	      vppcom_endpt_t client = { 0 }, local = { 0 }, orig = { 0 };
	      client.is_ip4 = VPPCOM_IS_IP4;
	      local.is_ip4 = VPPCOM_IS_IP4;
	      orig.is_ip4 = VPPCOM_IS_IP4;
	      uint8_t cip[4], lip[4], oip[4];
	      client.ip = cip;
	      local.ip = lip;
	      orig.ip = oip;
	      int rv = vppcom_session_accept (g_bridge.listen_sh, &client, 0);
	      if (rv < 0)
		continue;
	      uint32_t cs = (uint32_t) rv;
	      uint32_t llen = sizeof (local);
	      vppcom_session_attr (cs, VPPCOM_ATTR_GET_EXT_ENDPT, &local, &llen);
	      int has_orig = 0;
	      uint32_t olen = sizeof (orig);
	      if (vppcom_session_attr (cs, VPPCOM_ATTR_GET_ORIGINAL_DST, &orig,
				       &olen) == 0)
		has_orig = 1;
	      struct epoll_event cev = { 0 };
	      cev.events = EPOLLIN;
	      cev.data.u32 = cs;
	      vppcom_epoll_ctl (g_bridge.epoll_sh, EPOLL_CTL_ADD, cs, &cev);
	      vcl_send_opened (cs, &client, &local, &orig, has_orig);
	    }
	  else
	    {
	      int nread = vppcom_session_read (sh, buf, sizeof (buf));
	      if (nread <= 0)
		{
		  vcl_send_closed (sh, 1);
		  vppcom_session_close (sh);
		  vppcom_epoll_ctl (g_bridge.epoll_sh, EPOLL_CTL_DEL, sh, 0);
		  continue;
	        }
	      vcl_send_data (sh, buf, (uint32_t) nread);
	    }
	}
    }
  return 0;
}
#endif

static int
handle_dotnet_client (int fd)
{
  g_bridge.dotnet_fd = fd;
  zsb_header_t hdr;
  uint8_t payload[65536];
  int plen = recv_frame (fd, &hdr, payload, sizeof (payload));
  if (plen < 0 || hdr.type != ZSB_MSG_BRIDGE_HELLO)
    return -1;
  if (send_frame (fd, ZSB_MSG_BRIDGE_HELLO_ACK, "", 1, 0) < 0)
    return -1;

#ifndef ZSB_BUILD_MOCK
  pthread_t vcl_thread;
  if (!g_bridge.mock_mode)
    {
      if (vcl_start_listener () < 0)
	return -1;
      if (pthread_create (&vcl_thread, 0, vcl_worker, 0) != 0)
	return -1;
    }
#endif

  while (!g_bridge.stop)
    {
      struct pollfd p = { .fd = fd, .events = POLLIN };
      int pr = poll (&p, 1, 100);
      if (pr < 0 && errno != EINTR)
	break;
      if (pr == 0)
	continue;
      plen = recv_frame (fd, &hdr, payload, sizeof (payload));
      if (plen < 0)
	break;
      if (hdr.type == ZSB_MSG_SESSION_WRITE)
	{
	  if (handle_dotnet_write (payload, plen) < 0)
	    break;
	}
    }

#ifndef ZSB_BUILD_MOCK
  if (!g_bridge.mock_mode)
    {
      g_bridge.stop = 1;
      pthread_join (vcl_thread, 0);
      vppcom_app_destroy ();
    }
#endif
  g_bridge.dotnet_fd = -1;
  return 0;
}

static void
usage (const char *argv0)
{
  fprintf (stderr,
	   "Usage: %s [--mock] --socket PATH [--listen ADDR:PORT]\n"
	   "  --mock     Echo SessionWrite back as SessionData (no VCL)\n"
	   "  --socket   Unix socket for .NET SessionHost\n"
	   "  --listen   VCL TCP listen (default 0.0.0.0:10808)\n",
	   argv0);
}

int
main (int argc, char **argv)
{
  g_bridge.dotnet_fd = -1;
#ifdef ZSB_BUILD_MOCK
  g_bridge.mock_mode = 1;
#else
  g_bridge.mock_mode = 0;
#endif
  g_bridge.next_session_id = 1;
  strncpy (g_bridge.socket_path, "/run/zephyr/session-bridge.sock",
	   sizeof (g_bridge.socket_path) - 1);
  strncpy (g_bridge.listen_addr, "0.0.0.0:10808",
	   sizeof (g_bridge.listen_addr) - 1);

  for (int i = 1; i < argc; i++)
    {
      if (strcmp (argv[i], "--mock") == 0)
	g_bridge.mock_mode = 1;
      else if (strcmp (argv[i], "--socket") == 0 && i + 1 < argc)
	strncpy (g_bridge.socket_path, argv[++i], sizeof (g_bridge.socket_path) - 1);
      else if (strcmp (argv[i], "--listen") == 0 && i + 1 < argc)
	strncpy (g_bridge.listen_addr, argv[++i], sizeof (g_bridge.listen_addr) - 1);
      else if (strcmp (argv[i], "--help") == 0)
	{
	  usage (argv[0]);
	  return 0;
	}
    }

  int listen_fd = unix_listen (g_bridge.socket_path);
  if (listen_fd < 0)
    {
      perror ("unix_listen");
      return 1;
    }

  fprintf (stderr, "session-bridge listening on %s (%s)\n", g_bridge.socket_path,
	   g_bridge.mock_mode ? "mock" : "vcl");

  while (!g_bridge.stop)
    {
      int client = accept (listen_fd, 0, 0);
      if (client < 0)
	{
	  if (errno == EINTR)
	    continue;
	  perror ("accept");
	  break;
	}
      handle_dotnet_client (client);
      close (client);
    }

  close (listen_fd);
  unlink (g_bridge.socket_path);
  return 0;
}
