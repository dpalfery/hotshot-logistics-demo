import type { Page, WebSocketRoute } from '@playwright/test';

/** SignalR's JSON protocol ends every message with this record separator. */
const RECORD_SEPARATOR = '\u001e';

interface MockSocket {
  route: WebSocketRoute;
  handshakeDone: boolean;
  closed: boolean;
}

interface HubRead {
  socket: MockSocket;
  invocationId: string;
}

export interface SignalRMock {
  /** Number of sockets that completed the SignalR handshake and have not closed. */
  openConnections(): number;
  /** The Authorization header of every negotiate request, in order; undefined when the request had none. */
  negotiateAuthorizations(): (string | undefined)[];
  /** The URL of every WebSocket the client opened, in order. */
  socketUrls(): string[];
  /** Total negotiate attempts, including attempts that have not produced a socket yet. */
  connectionAttempts(): number;
  /** Number of GetJobStatusCounts hub invocations received. */
  jobStatusReads(): number;
  /** Release a handshake acknowledgement previously held by the holdHandshake option. */
  releaseHandshake(): void;
  /** Complete the oldest unanswered GetJobStatusCounts invocation. */
  completeJobStatusRead(snapshot: unknown): void;
  /** Fail the oldest unanswered GetJobStatusCounts invocation. */
  failJobStatusRead(error?: string): void;
  /** Close the current live socket to exercise automatic reconnect. */
  forceRecovery(): void;
  /** Invoke a client method (for example `LocationUpdate`) as the server would. Needs an open connection. */
  invoke(target: string, ...args: unknown[]): void;
}

/** Sends one server event to every supplied mock connection, as a hub broadcast would. */
export function broadcastSignalR(
  mocks: SignalRMock[],
  target: string,
  ...args: unknown[]
): void {
  mocks.forEach(mock => mock.invoke(target, ...args));
}

/**
 * Replaces the SignalR server at the network level: the negotiate request and the WebSocket are
 * answered by the test, so the app runs its real SignalR client unchanged. Call it before the page
 * loads (or reload afterwards), and only in the tests that need live updates.
 */
export async function mockSignalR(
  page: Page,
  options: { holdHandshake?: boolean } = {}
): Promise<SignalRMock> {
  const sockets: MockSocket[] = [];
  const negotiateAuthorizations: (string | undefined)[] = [];
  const pendingReads: HubRead[] = [];
  let connectionAttempts = 0;
  let jobStatusReads = 0;
  let handshakeHeld = options.holdHandshake ?? false;
  const pendingHandshakes: Array<() => void> = [];

  await page.route('**/realtime/negotiate**', async route => {
    // The client sends credentials, so CORS needs the exact origin rather than a wildcard
    const headers = {
      'access-control-allow-origin': route.request().headers()['origin'] ?? '',
      'access-control-allow-credentials': 'true',
      'access-control-allow-headers': 'x-requested-with, x-signalr-user-agent, content-type, authorization',
      'access-control-allow-methods': 'POST, OPTIONS',
    };
    if (route.request().method() === 'OPTIONS') {
      await route.fulfill({ status: 204, headers });
      return;
    }
    connectionAttempts += 1;
    negotiateAuthorizations.push(route.request().headers()['authorization']);
    await route.fulfill({
      status: 200,
      headers,
      contentType: 'application/json',
      body: JSON.stringify({
        negotiateVersion: 1,
        connectionId: 'test-connection',
        connectionToken: 'test-token',
        availableTransports: [{ transport: 'WebSockets', transferFormats: ['Text', 'Binary'] }],
      }),
    });
  });

  await page.routeWebSocket(/\/realtime\?/, route => {
    const socket: MockSocket = { route, handshakeDone: false, closed: false };
    sockets.push(socket);

    route.onMessage(message => {
      // The first message is the handshake request; answer it, then the client treats the connection as started
      if (!socket.handshakeDone && typeof message === 'string' && message.includes('"protocol"')) {
        const acknowledge = () => {
          route.send(`{}${RECORD_SEPARATOR}`);
          socket.handshakeDone = true;
        };
        if (handshakeHeld) {
          pendingHandshakes.push(acknowledge);
        } else {
          acknowledge();
        }
        return;
      }

      if (typeof message !== 'string') return;
      const invocation = JSON.parse(message.replace(RECORD_SEPARATOR, ''));
      if (invocation.type === 1 && invocation.target === 'GetJobStatusCounts') {
        jobStatusReads += 1;
        pendingReads.push({ socket, invocationId: invocation.invocationId });
      }
    });
    route.onClose(() => {
      socket.closed = true;
    });
  });

  const open = () => sockets.filter(socket => socket.handshakeDone && !socket.closed);

  return {
    openConnections: () => open().length,
    negotiateAuthorizations: () => [...negotiateAuthorizations],
    socketUrls: () => sockets.map(socket => socket.route.url()),
    connectionAttempts: () => connectionAttempts,
    jobStatusReads: () => jobStatusReads,
    releaseHandshake() {
      handshakeHeld = false;
      pendingHandshakes.splice(0).forEach(acknowledge => acknowledge());
    },
    completeJobStatusRead(snapshot) {
      const pending = pendingReads.shift();
      if (!pending) throw new Error('No pending GetJobStatusCounts invocation');
      pending.socket.route.send(
        JSON.stringify({ type: 3, invocationId: pending.invocationId, result: snapshot }) +
        RECORD_SEPARATOR
      );
    },
    failJobStatusRead(error = 'Hub read failed') {
      const pending = pendingReads.shift();
      if (!pending) throw new Error('No pending GetJobStatusCounts invocation');
      pending.socket.route.send(
        JSON.stringify({ type: 3, invocationId: pending.invocationId, error }) +
        RECORD_SEPARATOR
      );
    },
    forceRecovery() {
      const socket = open().at(-1);
      if (!socket) throw new Error('No open SignalR connection to force closed');
      socket.route.close({ code: 1011, reason: 'forced recovery' });
    },
    invoke(target, ...args) {
      const socket = open().at(-1);
      if (!socket) {
        throw new Error(`No open SignalR connection to invoke ${target} on`);
      }
      socket.route.send(JSON.stringify({ type: 1, target, arguments: args }) + RECORD_SEPARATOR);
    },
  };
}
