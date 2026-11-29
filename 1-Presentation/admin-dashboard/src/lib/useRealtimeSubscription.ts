'use client';

import { useEffect, useState } from 'react';
import { signalRService, SignalRService } from '@/services/signalr';

// One connection serves every mounted consumer. The last one to leave closes it.
let activeSubscribers = 0;

/**
 * Keeps the SignalR connection open while the calling component is mounted and registers its
 * handlers on it. `subscribe` registers the handlers and returns the function that removes them;
 * pass a stable function (`useCallback`), because a new one reconnects.
 *
 * The optional `beforeConnect` registers handlers that must see the first server message.
 * @returns the initial connection state.
 */
export function useRealtimeSubscription(
  subscribe: (service: SignalRService) => (() => void) | Promise<() => void>,
  beforeConnect?: (service: SignalRService) => () => void,
): 'connecting' | 'connected' | 'failed' {
  const [connectionState, setConnectionState] = useState<'connecting' | 'connected' | 'failed'>('connecting');

  useEffect(() => {
    // StrictMode runs this effect, its cleanup and this effect again: a connection attempt that
    // the cleanup has already cancelled must not register handlers or report a failure
    let cancelled = false;
    let unsubscribe: (() => void) | undefined;

    activeSubscribers += 1;
    const unsubscribeEarly = beforeConnect?.(signalRService);

    const connect = async () => {
      try {
        await signalRService.connect();
        if (cancelled) {
          if (activeSubscribers === 0) {
            void signalRService.disconnect().catch(error => {
              console.error('Failed to disconnect from SignalR:', error);
            });
          }
          return;
        }
        const cleanup = await subscribe(signalRService);
        if (cancelled) {
          cleanup();
          return;
        }
        unsubscribe = cleanup;
        setConnectionState('connected');
      } catch (error) {
        if (cancelled) return;
        console.error('Failed to connect to SignalR:', error);
        setConnectionState('failed');
      }
    };

    void connect();

    return () => {
      cancelled = true;
      unsubscribeEarly?.();
      unsubscribe?.();
      activeSubscribers -= 1;
      if (activeSubscribers > 0) return;

      activeSubscribers = 0;
      void signalRService.disconnect().catch(error => {
        console.error('Failed to disconnect from SignalR:', error);
      });
    };
  }, [subscribe, beforeConnect]);

  return connectionState;
}
