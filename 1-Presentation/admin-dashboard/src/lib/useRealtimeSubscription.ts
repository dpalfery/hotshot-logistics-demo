'use client';

import { useEffect, useState } from 'react';
import { signalRService, SignalRService } from '@/services/signalr';

let activeSubscribers = 0;

interface RealtimeLifecycleHooks {
  onReady?: (service: SignalRService, generation: number) => void;
  onUnavailable?: (error: unknown) => void;
  onLost?: () => void;
}

/**
 * Keeps the one shared SignalR connection alive. `subscribe` runs only after start readiness and
 * lifecycle hooks are generation-bound so an old connection cannot publish into a new one.
 */
export function useRealtimeSubscription(
  subscribe: (service: SignalRService) => () => void,
  hooks: RealtimeLifecycleHooks = {}
): boolean {
  const [connectionFailed, setConnectionFailed] = useState(false);
  const { onReady, onUnavailable, onLost } = hooks;

  useEffect(() => {
    let cancelled = false;
    let unsubscribe: (() => void) | undefined;
    activeSubscribers += 1;

    const unsubscribeLifecycle = signalRService.onConnectionLifecycle(event => {
      if (cancelled) return;
      if (event.status === 'ready') {
        setConnectionFailed(false);
        onReady?.(signalRService, event.generation);
      } else {
        setConnectionFailed(true);
        onLost?.();
      }
    });

    void signalRService.connect()
      .then(() => {
        if (cancelled) return;
        setConnectionFailed(false);
        unsubscribe = subscribe(signalRService);
        onReady?.(signalRService, signalRService.connectionGeneration);
      })
      .catch(error => {
        if (cancelled) return;
        console.error('Failed to connect to SignalR:', error);
        setConnectionFailed(true);
        onUnavailable?.(error);
      });

    return () => {
      cancelled = true;
      unsubscribeLifecycle();
      unsubscribe?.();
      activeSubscribers -= 1;
      if (activeSubscribers > 0) return;
      // React StrictMode runs every cleanup immediately before remounting the same subscribers.
      // Deferring the final close to a microtask lets that remount keep the one pending start.
      void Promise.resolve().then(() => {
        if (activeSubscribers > 0) return;
        activeSubscribers = 0;
        void signalRService.disconnect().catch(error => {
          console.error('Failed to disconnect from SignalR:', error);
        });
      });
    };
  }, [subscribe, onReady, onUnavailable, onLost]);

  return connectionFailed;
}
