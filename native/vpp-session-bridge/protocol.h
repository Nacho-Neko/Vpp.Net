#ifndef ZEPHYR_SESSION_BRIDGE_PROTOCOL_H
#define ZEPHYR_SESSION_BRIDGE_PROTOCOL_H

#include <stdint.h>

#define ZSB_MAGIC 0x5A504853u /* "ZPHS" */
#define ZSB_VERSION 1
#define ZSB_HEADER_BYTES 12
#define ZSB_MAX_PAYLOAD (16u * 1024u * 1024u)

typedef enum
{
  ZSB_MSG_BRIDGE_HELLO = 1,
  ZSB_MSG_BRIDGE_HELLO_ACK = 2,
  ZSB_MSG_SESSION_OPENED = 3,
  ZSB_MSG_SESSION_DATA = 4,
  ZSB_MSG_SESSION_CLOSED = 5,
  ZSB_MSG_SESSION_WRITE = 6,
  ZSB_MSG_BRIDGE_ERROR = 7,
} zsb_msg_type_t;

typedef struct
{
  uint32_t magic;
  uint8_t version;
  uint8_t type;
  uint16_t flags;
  uint32_t payload_len;
} __attribute__ ((packed)) zsb_header_t;

typedef struct
{
  uint64_t session_id;
  uint32_t vpp_session_handle;
  uint8_t client_ip[4];
  uint16_t client_port;
  uint8_t local_ip[4];
  uint16_t local_port;
  uint32_t open_flags;
  uint8_t original_ip[4];
  uint16_t original_port;
} __attribute__ ((packed)) zsb_session_opened_t;

#endif /* ZEPHYR_SESSION_BRIDGE_PROTOCOL_H */
