'use client';

import { useCallback } from 'react';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { ClipboardList, Hourglass, Inbox, Truck, type LucideIcon } from 'lucide-react';
import { useRealtimeSubscription } from '@/lib/useRealtimeSubscription';
import { apiService, parseJobStatusCounts } from '@/services/api';
import { SignalRService } from '@/services/signalr';
import { JobStatusCounts } from '@/types';
import { StatCard, StatValue } from './StatCard';

// Not under the 'jobs' prefix: a JobStatusUpdated refetch of the job queries must not re-request the
// counts, which the server pushes itself
export const JOB_STATUS_COUNTS_QUERY_KEY = ['job-status-counts'] as const;

interface StatusCard {
  label: string;
  key: keyof Omit<JobStatusCounts, 'total'>;
  testId: string;
  Icon: LucideIcon;
  colourClassName: string;
}

const STATUS_CARDS: readonly StatusCard[] = [
  { label: 'Pending', key: 'pending', testId: 'job-status-count-pending', Icon: Hourglass, colourClassName: 'bg-[#3B82F6]' },
  { label: 'Assigned', key: 'assigned', testId: 'job-status-count-assigned', Icon: ClipboardList, colourClassName: 'bg-[#0EA5E9]' },
  { label: 'EnRoute', key: 'enRoute', testId: 'job-status-count-enroute', Icon: Truck, colourClassName: 'bg-[#0284C7]' },
  { label: 'Received', key: 'received', testId: 'job-status-count-received', Icon: Inbox, colourClassName: 'bg-[#0369A1]' },
];

/**
 * The number of jobs in each status, read from the platform once and then kept current by the
 * counts the server pushes after every change. A lost connection may have missed a push, so the
 * counts are read again when it comes back. The group has its own loading and error states and
 * never holds up the rest of the overview.
 */
export function JobStatusCards() {
  const queryClient = useQueryClient();

  const countsQuery = useQuery({
    queryKey: JOB_STATUS_COUNTS_QUERY_KEY,
    queryFn: () => apiService.getJobStatusCounts(),
    retry: false,
  });

  const subscribeToCounts = useCallback((service: SignalRService) => {
    const applyPushedCounts = (payload: unknown) => {
      try {
        queryClient.setQueryData(JOB_STATUS_COUNTS_QUERY_KEY, parseJobStatusCounts(payload, 'JobStatusCountsUpdated'));
      } catch (error) {
        console.error('Ignoring malformed job status counts:', error);
        void queryClient.invalidateQueries({ queryKey: JOB_STATUS_COUNTS_QUERY_KEY });
      }
    };
    const rereadCounts = () => {
      void queryClient.invalidateQueries({ queryKey: JOB_STATUS_COUNTS_QUERY_KEY });
    };
    service.onJobStatusCountsUpdated(applyPushedCounts);
    service.onReconnected(rereadCounts);
    return () => {
      service.offJobStatusCountsUpdated(applyPushedCounts);
      service.offReconnected(rereadCounts);
    };
  }, [queryClient]);
  useRealtimeSubscription(subscribeToCounts);

  const statFor = (card: StatusCard): StatValue => {
    if (countsQuery.isError) return { status: 'error' };
    if (countsQuery.data === undefined) return { status: 'loading' };
    return { status: 'data', value: countsQuery.data[card.key] };
  };

  return (
    <section aria-labelledby="job-status-counts-heading" data-testid="job-status-counts">
      <h2 id="job-status-counts-heading" className="sr-only">Jobs by status</h2>
      {countsQuery.isError && (
        <p role="alert" className="mb-2 text-sm text-red-600">
          Error loading job status counts
        </p>
      )}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-6">
        {STATUS_CARDS.map(card => (
          <StatCard
            key={card.key}
            label={card.label}
            icon={<card.Icon className="h-5 w-5 text-white" aria-hidden="true" data-testid={`${card.testId}-icon`} />}
            iconClassName={card.colourClassName}
            testId={card.testId}
            stat={statFor(card)}
            cardTestId="job-status-card"
          />
        ))}
      </div>
    </section>
  );
}
