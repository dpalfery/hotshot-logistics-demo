'use client';

import { useCallback } from 'react';
import { useQueries, useQuery, useQueryClient } from '@tanstack/react-query';
import { useRealtimeSubscription } from './useRealtimeSubscription';
import { apiService } from '@/services/api';
import { SignalRService } from '@/services/signalr';
import { JobStatus } from '@/types';
import type { StatValue } from '@/components/dashboard/StatCard';
import type { RecentJobsState } from '@/components/dashboard/RecentJobs';

export const DASHBOARD_JOB_STATUSES = [
  JobStatus.Pending,
  JobStatus.Assigned,
  JobStatus.EnRoute,
  JobStatus.Received
] as const;

function statFor<T>(
  query: { isPending: boolean; isError: boolean; data: T | undefined },
  count: (data: T) => number
): StatValue {
  if (query.isError) return { status: 'error' };
  if (query.isPending || query.data === undefined) return { status: 'loading' };
  return { status: 'data', value: count(query.data) };
}

export function useDashboardOverviewData() {
  const queryClient = useQueryClient();
  const jobsQuery = useQuery({
    queryKey: ['jobs'],
    queryFn: () => apiService.getJobs(),
    retry: false,
  });
  const activeJobsQuery = useQuery({
    queryKey: ['jobs', 'active-count'],
    queryFn: () => apiService.getActiveJobCount(),
    retry: false,
  });
  const driversQuery = useQuery({
    queryKey: ['drivers'],
    queryFn: () => apiService.getDrivers(),
    retry: false,
  });
  const invoicesQuery = useQuery({
    queryKey: ['invoices'],
    queryFn: () => apiService.getInvoices(),
    retry: false,
  });
  const statusCountQueries = useQueries({
    queries: DASHBOARD_JOB_STATUSES.map(status => ({
      queryKey: ['jobs', 'status-count', status],
      queryFn: ({ signal }: { signal: AbortSignal }) => apiService.getJobStatusCount(status, signal),
      retry: false,
    }))
  });

  const refresh = useCallback((queryKey: readonly unknown[], invalidateKey: readonly unknown[] = queryKey) => {
    void queryClient.cancelQueries({ queryKey: [...queryKey] }).then(() =>
      queryClient.invalidateQueries({ queryKey: [...invalidateKey] })
    );
  }, [queryClient]);

  const subscribeToJobUpdates = useCallback((service: SignalRService) => {
    const refreshJobs = () => refresh(['jobs', 'status-count'], ['jobs']);
    const reconcileStatusCounts = () => refresh(['jobs', 'status-count']);
    service.onJobStatusUpdated(refreshJobs);
    const unsubscribeReconnected = service.onReconnected(reconcileStatusCounts);
    reconcileStatusCounts();
    return () => {
      service.offJobStatusUpdated(refreshJobs);
      unsubscribeReconnected();
    };
  }, [refresh]);
  const liveUpdatesFailed = useRealtimeSubscription(subscribeToJobUpdates);

  const recentJobs: RecentJobsState = jobsQuery.isError
    ? { status: 'error' }
    : jobsQuery.data
      ? { status: 'data', jobs: jobsQuery.data.items }
      : { status: 'loading' };

  return {
    headline: [
      statFor(jobsQuery, result => result.totalCount),
      statFor(activeJobsQuery, count => count),
      statFor(driversQuery, drivers => drivers.filter(driver => driver.isActive).length),
      statFor(invoicesQuery, result => result.items.length),
    ] as const,
    statusCounts: DASHBOARD_JOB_STATUSES.map((status, index) => ({
      status,
      stat: statFor(statusCountQueries[index], count => count),
    })),
    failedStatistics: [
      jobsQuery.isError ? 'jobs' : null,
      activeJobsQuery.isError ? 'active jobs' : null,
      driversQuery.isError ? 'drivers' : null,
      invoicesQuery.isError ? 'invoices' : null,
    ].filter((name): name is string => name !== null),
    recentJobs,
    liveUpdatesFailed,
  };
}
