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
  const operation = useRef(0);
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
    operation.current += 1;
    revision.current = 0;
    setState({ status: 'loading' });
    void service.getJobStatusCounts()
      .then(snapshot => applySnapshot(service, generation, snapshot))
      .catch(error => {
        if (
          !mounted.current ||
          !service.isGenerationReady(generation) ||
          revision.current > 0
        ) return;
        console.error('Failed to read job status counts:', error);
        setState({ status: 'error' });
      });
  }, [applySnapshot]);

  const fallback = useCallback(() => {
    if (fallbackAttempted.current) return;
    fallbackAttempted.current = true;
    const fallbackOperation = operation.current;
    const request = initialFallback ?? apiService.getJobStatusCounts();
    initialFallback = request;
    void request.then(
      counts => {
        if (initialFallback === request) initialFallback = null;
        if (mounted.current && operation.current === fallbackOperation) {
          setState({ status: 'data', counts });
        }
      },
      error => {
        if (initialFallback === request) initialFallback = null;
        console.error('Failed to load job status counts:', error);
        if (mounted.current && operation.current === fallbackOperation) {
          setState({ status: 'error' });
        }
      }
    );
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
