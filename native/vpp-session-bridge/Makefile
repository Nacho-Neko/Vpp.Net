CC ?= gcc
CFLAGS ?= -O2 -Wall -Wextra -pthread
LDFLAGS ?=

VPP_LIBDIR ?= /usr/lib/x86_64-linux-gnu

.PHONY: all mock clean

all: vpp-session-bridge

mock: vpp-session-bridge-mock

vpp-session-bridge: bridge.c protocol.h
	$(CC) $(CFLAGS) -o $@ bridge.c \
		-I/usr/include \
		-L$(VPP_LIBDIR) \
		-lvppcom -lvlibmemoryclient -lvlibapi -lsvm -lvppinfra \
		$(LDFLAGS)

vpp-session-bridge-mock: bridge.c protocol.h
	$(CC) $(CFLAGS) -DZSB_BUILD_MOCK -o $@ bridge.c $(LDFLAGS)

clean:
	rm -f vpp-session-bridge vpp-session-bridge-mock
