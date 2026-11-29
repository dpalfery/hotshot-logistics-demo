'use client';

import { useCallback, useState } from 'react';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { ClipboardList, Hourglass, Inbox, Truck } from 'lucide-react';
import Link from 'next/link';
import { useRealtimeSubscription } from '@/lib/useRealtimeSubscription';
import { apiService, parseJobStatusCounts } from '@/services/api';
import { SignalRService } from '@/services/signalr';
import { JOB_STATUS_COUNTS_UPDATED_EVENT } from '@/services/signalr-events';
import { JobStatus } from '@/types';
import { StatCard, StatValue } from './StatCard';
import { RecentJobs, RecentJobsState } from './RecentJobs';

const statusCountsKey = ['job-status-counts'] as const;
const statsGrid = 'grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-6';
const statusCards = [
  { label: JobStatus.Pending, key: 'pending', Icon: Hourglass, color: 'bg-[#3B82F6]' },
  { label: JobStatus.Assigned, key: 'assigned', Icon: ClipboardList, color: 'bg-[#0EA5E9]' },
  { label: JobStatus.EnRoute, key: 'enRoute', Icon: Truck, color: 'bg-[#0284C7]' },
  { label: JobStatus.Received, key: 'received', Icon: Inbox, color: 'bg-[#0369A1]' },
] as const;

export function DashboardOverview() {
  const queryClient = useQueryClient();
  const [statusCountsReady, setStatusCountsReady] = useState(false);
  const [statusSubscriptionFailed, setStatusSubscriptionFailed] = useState(false);

  const jobsQuery = useQuery({
    queryKey: ['jobs'],
    queryFn: () => apiService.getJobs(),
    retry: false,
  });

  // Counted by the server across every page, so it needs a request of its own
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

  const statFor = <T,>(
    query: { isPending: boolean; isError: boolean; data: T | undefined },
    count: (data: T) => number
  ): StatValue => {
    if (query.isError) return { status: 'error' };
    if (query.isPending || query.data === undefined) return { status: 'loading' };
    return { status: 'data', value: count(query.data) };
  };

  const totalJobs = statFor(jobsQuery, result => result.totalCount);
  const activeJobs = statFor(activeJobsQuery, count => count);
  const activeDrivers = statFor(driversQuery, drivers => drivers.filter(driver => driver.isActive).length);
  // The API returns only overdue invoices, so the count is the number of items
  const overdueInvoices = statFor(invoicesQuery, result => result.items.length);

  const failedStatistics = [
    jobsQuery.isError ? 'jobs' : null,
    activeJobsQuery.isError ? 'active jobs' : null,
    driversQuery.isError ? 'drivers' : null,
    invoicesQuery.isError ? 'invoices' : null,
  ].filter(name => name !== null);

  // Keep the existing headline and recent-job refresh separate from pushed status counts.
  const subscribeToJobUpdates = useCallback((service: SignalRService) => {
    let active = true;
    const refreshJobs = () => {
      queryClient.invalidateQueries({ queryKey: ['jobs'] });
    };
    service.onJobStatusUpdated(refreshJobs);

    const offCounts = service.onJobStatusCountsUpdated(payload => {
      try {
        const counts = parseJobStatusCounts(payload, JOB_STATUS_COUNTS_UPDATED_EVENT);
        // A pushed snapshot takes precedence over an HTTP read still in flight.
        void queryClient.cancelQueries({ queryKey: statusCountsKey });
        queryClient.setQueryData(statusCountsKey, counts);
      } catch (error) {
        console.error('Invalid job status counts update:', error);
      }
    });

    const subscribeThenRead = async (reconnected: boolean) => {
      try {
        await service.subscribeToJobStatusCounts();
        if (active) setStatusSubscriptionFailed(false);
      } catch (error) {
        if (!active) return;
        console.error('Failed to subscribe to job status counts:', error);
        setStatusSubscriptionFailed(true);
      }
      if (!active) return;
      setStatusCountsReady(true);
      if (reconnected) {
        await queryClient.cancelQueries({ queryKey: statusCountsKey });
        if (active) await queryClient.refetchQueries({ queryKey: statusCountsKey });
      }
    };

    const offReconnect = service.onReconnected(() => { void subscribeThenRead(true); });
    void subscribeThenRead(false);
    return () => {
      active = false;
      service.offJobStatusUpdated(refreshJobs);
      offCounts();
      offReconnect();
    };
  }, [queryClient]);
  const liveUpdatesFailed = useRealtimeSubscription(subscribeToJobUpdates);

  const statusCountsQuery = useQuery({
    queryKey: statusCountsKey,
    queryFn: ({ signal }) => apiService.getJobStatusCounts(signal),
    enabled: statusCountsReady || liveUpdatesFailed,
    retry: false,
    networkMode: 'always',
    refetchOnWindowFocus: false,
    refetchOnReconnect: false,
  });

  const recentJobs: RecentJobsState = jobsQuery.isError
    ? { status: 'error' }
    : jobsQuery.data
      ? { status: 'data', jobs: jobsQuery.data.items }
      : { status: 'loading' };

  return (
    <div className="min-h-screen bg-gray-50">
      {/* Navigation Sidebar */}
      <nav className="bg-white shadow-sm">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
          <div className="flex justify-between h-16">
            <div className="flex">
              <div className="flex-shrink-0 flex items-center">
                <h2 className="text-xl font-semibold text-gray-900">Hotshot Logistics</h2>
              </div>
              <div className="sm:ml-6 sm:flex sm:space-x-8">
                <Link href="/" className="bg-blue-50 text-blue-700 border-r-2 border-blue-700 inline-flex items-center px-1 pt-1 text-sm font-medium">
                  Dashboard
                </Link>
                <Link href="/jobs" className="text-gray-500 hover:text-gray-700 inline-flex items-center px-1 pt-1 text-sm font-medium">
                  Jobs
                </Link>
                <Link href="/drivers" className="text-gray-500 hover:text-gray-700 inline-flex items-center px-1 pt-1 text-sm font-medium">
                  Drivers
                </Link>
                <Link href="/billing" className="text-gray-500 hover:text-gray-700 inline-flex items-center px-1 pt-1 text-sm font-medium">
                  Billing
                </Link>
                <Link href="/tracking" className="text-gray-500 hover:text-gray-700 inline-flex items-center px-1 pt-1 text-sm font-medium">
                  Tracking
                </Link>
              </div>
            </div>
            <div className="hidden sm:ml-4 sm:flex sm:items-center">
              <div className="text-sm text-gray-700">
                <span className="font-medium">Admin User</span>
                <span className="text-gray-500 ml-2">admin@hotshotlogistics.com</span>
              </div>
            </div>
          </div>
        </div>
      </nav>

      <div className="max-w-7xl mx-auto py-6 sm:px-6 lg:px-8">
        <div className="px-4 py-6 sm:px-0">
          <div className="space-y-6">
            <div>
              <h1 className="text-2xl font-bold text-gray-900">Dashboard Overview</h1>
              <p className="text-gray-600">Welcome to Hotshot Logistics Admin Dashboard</p>
            </div>

            {(liveUpdatesFailed || statusSubscriptionFailed) && (
              <p role="alert" className="text-sm text-red-600">
                Live updates are unavailable: the connection to the server failed.
              </p>
            )}

            {/* Stats Cards */}
            {failedStatistics.length > 0 && (
              <p role="alert" className="text-sm text-red-600">
                Error loading statistics ({failedStatistics.join(', ')})
              </p>
            )}
            <div className={statsGrid} data-testid="stats-container">
              <StatCard label="Total Jobs" badge="J" iconClassName="bg-blue-500" testId="metric-total-jobs" stat={totalJobs} />
              <StatCard label="Active Jobs" badge="A" iconClassName="bg-green-500" testId="metric-active-jobs" stat={activeJobs} />
              <StatCard label="Active Drivers" badge="D" iconClassName="bg-yellow-500" testId="metric-active-drivers" stat={activeDrivers} />
              <StatCard label="Overdue Invoices" badge="O" iconClassName="bg-red-500" testId="metric-overdue-invoices" stat={overdueInvoices} />
            </div>

            <section aria-label="Job status counts" aria-busy={statusCountsQuery.isPending}>
              {statusCountsQuery.isError && (
                <p role="alert" className="mb-3 text-sm text-red-600">Error loading job status counts</p>
              )}
              <div className={statsGrid}>
                {statusCards.map(({ label, key, Icon, color }) => (
                  <StatCard
                    key={key}
                    label={label}
                    badge={<Icon size={16} />}
                    iconClassName={color}
                    testId={`status-count-${key}`}
                    stat={statFor(statusCountsQuery, counts => counts[key])}
                  />
                ))}
              </div>
            </section>

            <RecentJobs state={recentJobs} />

            {/* Quick Actions */}
            <div className="bg-white shadow rounded-lg">
              <div className="px-4 py-5 sm:p-6">
                <h3 className="text-lg leading-6 font-medium text-gray-900">Quick Actions</h3>
                <div className="mt-5 grid grid-cols-1 gap-3 sm:grid-cols-3">
                  <Link href="/jobs?action=create" className="inline-flex items-center justify-center px-4 py-2 border border-transparent text-sm font-medium rounded-md text-white bg-blue-600 hover:bg-blue-700">
                    Create New Job
                  </Link>
                  <Link href="/drivers?action=add" className="inline-flex items-center justify-center px-4 py-2 border border-gray-300 text-sm font-medium rounded-md text-gray-700 bg-white hover:bg-gray-50">
                    Add Driver
                  </Link>
                  <Link href="/billing?action=generate" className="inline-flex items-center justify-center px-4 py-2 border border-gray-300 text-sm font-medium rounded-md text-gray-700 bg-white hover:bg-gray-50">
                    Generate Invoice
                  </Link>
                </div>
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>
  );
}