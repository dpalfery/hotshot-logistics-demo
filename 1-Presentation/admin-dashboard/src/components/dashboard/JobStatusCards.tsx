'use client';

import { useCallback, useState } from 'react';
import { ClipboardList, Hourglass, Inbox, Truck } from 'lucide-react';
import { useRealtimeSubscription } from '@/lib/useRealtimeSubscription';
import { apiService, parseJobStatusSummary } from '@/services/api';
import { JOB_STATUS_SUMMARY_UPDATED_EVENT } from '@/services/signalr-events';
import type { SignalRService } from '@/services/signalr';
import { JobStatus, type JobStatusSummary } from '@/types';
import { STAT_CARD_GRID, StatCard } from './StatCard';

const cards = [
  { key: 'pending', label: JobStatus.Pending, icon: Hourglass, color: 'bg-[#3B82F6]' },
  { key: 'assigned', label: JobStatus.Assigned, icon: ClipboardList, color: 'bg-[#0EA5E9]' },
  { key: 'enRoute', label: JobStatus.EnRoute, icon: Truck, color: 'bg-[#0284C7]' },
  { key: 'received', label: JobStatus.Received, icon: Inbox, color: 'bg-[#0369A1]' },
] as const;

type SummaryState = { status: 'loading' | 'error' } | { status: 'data'; counts: JobStatusSummary };

export function JobStatusCards() {
  const [summary, setSummary] = useState<SummaryState>({ status: 'loading' });

  const load = useCallback(async (signal: AbortSignal, service?: SignalRService) => {
    if (service) {
      try {
        await service.joinDashboardUpdates();
      } catch (error) {
        if (!signal.aborted) console.error('Unable to join dashboard updates:', error);
      }
    }

    if (signal.aborted) return;
    try {
      const counts = await apiService.getJobStatusSummary(signal);
      if (!signal.aborted) setSummary({ status: 'data', counts });
    } catch (error) {
      if (signal.aborted) return;
      console.error('Unable to load job status counts:', error);
      setSummary({ status: 'error' });
    }
  }, []);

  const subscribe = useCallback((service: SignalRService) => {
    let request: AbortController | undefined;
    const refresh = () => {
      request?.abort();
      request = new AbortController();
      void load(request.signal, service);
    };

    const removeSummaryHandler = service.onJobStatusSummaryUpdated(data => {
      // A newer push wins over an initial or reconnect response still in flight.
      request?.abort();
      try {
        setSummary({ status: 'data', counts: parseJobStatusSummary(data, JOB_STATUS_SUMMARY_UPDATED_EVENT) });
      } catch (error) {
        console.error('Unable to read pushed job status counts:', error);
        setSummary({ status: 'error' });
      }
    });
    const removeReconnectHandler = service.onReconnected(refresh);
    refresh();

    return () => {
      request?.abort();
      removeReconnectHandler();
      removeSummaryHandler();
    };
  }, [load]);

  const loadWithoutRealtime = useCallback(() => {
    const request = new AbortController();
    void load(request.signal);
    return () => request.abort();
  }, [load]);

  useRealtimeSubscription(subscribe, loadWithoutRealtime);

  return (
    <section aria-label="Job status counts" aria-busy={summary.status === 'loading'}>
      {summary.status === 'error' && (
        <p role="alert" className="mb-2 text-sm text-red-600">Error loading job status counts</p>
      )}
      <div className={STAT_CARD_GRID}>
        {cards.map(({ key, label, icon: Icon, color }) => (
          <StatCard
            key={key}
            label={label}
            icon={<Icon aria-hidden="true" className="h-5 w-5 text-white" />}
            iconClassName={color}
            testId={`job-status-${key}`}
            stat={summary.status === 'data' ? { status: 'data', value: summary.counts[key] } : { status: summary.status }}
          />
        ))}
      </div>
    </section>
  );
}
