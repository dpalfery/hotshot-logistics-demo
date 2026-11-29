import { ClipboardList, Hourglass, Inbox, Truck } from 'lucide-react';
import { JobStatus, JobStatusSummary } from '@/types';
import { StatCard, StatValue } from './StatCard';

export type JobStatusSummaryState =
  | { status: 'loading' }
  | { status: 'error' }
  | { status: 'data'; summary: JobStatusSummary };

const STATUS_CARDS = [
  {
    label: JobStatus.Pending,
    key: 'pending',
    color: '#3B82F6',
    icon: Hourglass
  },
  {
    label: JobStatus.Assigned,
    key: 'assigned',
    color: '#0EA5E9',
    icon: ClipboardList
  },
  {
    label: JobStatus.EnRoute,
    key: 'enRoute',
    color: '#0284C7',
    icon: Truck
  },
  {
    label: JobStatus.Received,
    key: 'received',
    color: '#0369A1',
    icon: Inbox
  }
] as const;

export function JobStatusCards({ state }: { state: JobStatusSummaryState }) {
  const statFor = (key: keyof JobStatusSummary): StatValue => {
    if (state.status === 'loading') return { status: 'loading' };
    if (state.status === 'error') return { status: 'error' };
    return { status: 'data', value: state.summary[key] };
  };

  return (
    <section aria-label="Job status counts" data-testid="job-status-summary">
      {state.status === 'loading' && (
        <span className="sr-only" data-testid="status-summary-loading">Loading job status counts</span>
      )}
      {state.status === 'error' && (
        <p role="alert" className="mb-3 text-sm text-red-600">Error loading job status counts</p>
      )}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-6">
        {STATUS_CARDS.map(({ label, key, color, icon: Icon }) => (
          <StatCard
            key={key}
            label={label}
            icon={<Icon aria-hidden="true" className="h-5 w-5 text-white" />}
            iconClassName=""
            iconStyle={{ backgroundColor: color }}
            cardTestId={`status-card-${label}`}
            testId={`status-count-${label}`}
            stat={statFor(key)}
          />
        ))}
      </div>
    </section>
  );
}
