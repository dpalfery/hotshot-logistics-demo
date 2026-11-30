'use client';

import { useCallback, useEffect, useRef } from 'react';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { ClipboardList, Hourglass, Inbox, Truck } from 'lucide-react';
import { useRealtimeSubscription } from '@/lib/useRealtimeSubscription';
import { apiService, parseJobStatusSummary } from '@/services/api';
import type { SignalRService } from '@/services/signalr';
import { JOB_STATUS_SUMMARY_UPDATED_EVENT } from '@/services/signalr-events';
import type { JobStatusSummary } from '@/types';
import { StatCard, type StatValue } from './StatCard';

const summaryKey = ['job-status-summary'];
const startupSubscriptionGraceMs = 2_000;
const cards = [
  { key: 'pending', label: 'Pending', badge: 'bg-[#3B82F6]', Icon: Hourglass },
  { key: 'assigned', label: 'Assigned', badge: 'bg-[#0EA5E9]', Icon: ClipboardList },
  { key: 'enRoute', label: 'EnRoute', badge: 'bg-[#0284C7]', Icon: Truck },
  { key: 'received', label: 'Received', badge: 'bg-[#0369A1]', Icon: Inbox },
] as const satisfies readonly { key: keyof JobStatusSummary; label: string; badge: string; Icon: typeof Truck }[];

export function JobStatusCards({ gridClassName }: { gridClassName: string }) {
  const queryClient = useQueryClient();
  const startedRead = useRef(false);
  const { data, isError, refetch } = useQuery({
    queryKey: summaryKey,
    queryFn: ({ signal }) => apiService.getJobStatusSummary(signal),
    enabled: false,
    retry: false,
  });

  const readSnapshot = useCallback(() => {
    startedRead.current = true;
    void queryClient.cancelQueries({ queryKey: summaryKey });
    void refetch();
  }, [queryClient, refetch]);

  const subscribe = useCallback((service: SignalRService) => {
    let active = true;
    const receive = (payload: unknown) => {
      try {
        const summary = parseJobStatusSummary(payload, JOB_STATUS_SUMMARY_UPDATED_EVENT);
        // A pushed snapshot takes precedence over an HTTP snapshot already in flight.
        void queryClient.cancelQueries({ queryKey: summaryKey });
        queryClient.setQueryData(summaryKey, summary);
      } catch (error) {
        console.error('Invalid job status summary update:', error);
      }
    };
    const synchronize = async (reconnected: boolean) => {
      try {
        await service.subscribeToJobStatusSummary();
      } catch (error) {
        console.error('Failed to subscribe to job status counts:', error);
        if (!reconnected && startedRead.current) return;
      }
      if (active) readSnapshot();
    };
    const stopUpdates = service.onJobStatusSummaryUpdated(receive);
    const stopReconnect = service.onReconnected(() => { void synchronize(true); });
    void synchronize(false);
    return () => {
      active = false;
      stopUpdates();
      stopReconnect();
    };
  }, [queryClient, readSnapshot]);
  const connectionFailed = useRealtimeSubscription(subscribe);

  useEffect(() => {
    const readIfNeeded = () => {
      if (!startedRead.current) readSnapshot();
    };
    if (connectionFailed) {
      readIfNeeded();
      return;
    }

    // Let the hub subscribe first, but don't leave the HTTP data blocked on a slow handshake.
    const timeout = window.setTimeout(readIfNeeded, startupSubscriptionGraceMs);
    return () => window.clearTimeout(timeout);
  }, [connectionFailed, readSnapshot]);

  return (
    <section aria-label="Jobs by status" aria-busy={!data && !isError}>
      {isError && <p role="alert" className="mb-2 text-sm text-red-600">Error loading job status counts</p>}
      <div className={gridClassName}>
        {cards.map(({ key, label, badge, Icon }) => {
          const stat: StatValue = isError ? { status: 'error' }
            : data ? { status: 'data', value: data[key] }
              : { status: 'loading' };
          return (
            <StatCard key={key} label={label} iconClassName={badge}
              icon={<Icon className="h-4 w-4 text-white" aria-hidden="true" />}
              testId={`status-${key}`} stat={stat} />
          );
        })}
      </div>
    </section>
  );
}
