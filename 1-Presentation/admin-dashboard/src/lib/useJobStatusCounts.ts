'use client';

import { useCallback, useEffect, useRef, useState } from 'react';
import type { JobStatusCounts } from '@/types';
import { apiService } from '@/services/api';
import { useRealtimeSubscription } from './useRealtimeSubscription';
import type { SignalRService } from '@/services/signalr';

export type JobStatusCountsState =
  | { status: 'loading' }
  | { status: 'error' }
  | { status: 'data'; counts: JobStatusCounts };

let initialFallback: Promise<JobStatusCounts> | null = null;

export function useJobStatusCounts(): JobStatusCountsState {
  const [state, setState] = useState<JobStatusCountsState>({ status: 'loading' });
  const mounted = useRef(false);
  const revision = useRef(0);
  const fallbackAttempted = useRef(false);

  useEffect(() => {
    mounted.current = true;
    return () => { mounted.current = false; };
  }, []);

  const applySnapshot = useCallback((service: SignalRService, generation: number, snapshot: Awaited<ReturnType<SignalRService['getJobStatusCounts']>>) => {
    if (!mounted.current || !service.isGenerationReady(generation) || snapshot.revision <= revision.current) return;
    revision.current = snapshot.revision;
    setState({ status: 'data', counts: snapshot.counts });
  }, []);

  const subscribe = useCallback((service: SignalRService) => {
    const onPush = (snapshot: Awaited<ReturnType<SignalRService['getJobStatusCounts']>>) => {
      applySnapshot(service, service.connectionGeneration, snapshot);
    };
    const onInvalid = (error: unknown) => {
      console.error('Invalid job status counts update:', error);
      if (mounted.current) setState({ status: 'error' });
    };
    service.onJobStatusCountsUpdated(onPush, onInvalid);
    return () => service.offJobStatusCountsUpdated(onPush);
  }, [applySnapshot]);

  const readWhenReady = useCallback((service: SignalRService, generation: number) => {
    revision.current = 0;
    setState({ status: 'loading' });
    void service.getJobStatusCounts()
      .then(snapshot => applySnapshot(service, generation, snapshot))
      .catch(error => {
        if (!mounted.current || !service.isGenerationReady(generation)) return;
        console.error('Failed to read job status counts:', error);
        setState({ status: 'error' });
      });
  }, [applySnapshot]);

  const fallback = useCallback(() => {
    if (fallbackAttempted.current) return;
    fallbackAttempted.current = true;
    initialFallback ??= apiService.getJobStatusCounts();
    void initialFallback
      .then(counts => {
        if (mounted.current) setState({ status: 'data', counts });
      })
      .catch(error => {
        console.error('Failed to load job status counts:', error);
        if (mounted.current) setState({ status: 'error' });
      });
  }, []);

  const onLost = useCallback(() => {
    if (mounted.current) setState({ status: 'error' });
  }, []);

  useRealtimeSubscription(subscribe, {
    onReady: readWhenReady,
    onUnavailable: fallback,
    onLost
  });

  return state;
}
