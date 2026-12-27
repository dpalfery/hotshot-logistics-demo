import { ClipboardList, Hourglass, Inbox, Truck } from 'lucide-react';
import type { JobStatusSummary } from '@/services/job-status-summary';
import { JobStatus } from '@/types';
import { StatCard } from './StatCard';

const statusCards = [
  { key: 'pending', label: JobStatus.Pending, Icon: Hourglass, color: 'bg-[#3B82F6]' },
  { key: 'assigned', label: JobStatus.Assigned, Icon: ClipboardList, color: 'bg-[#0EA5E9]' },
  { key: 'enRoute', label: JobStatus.EnRoute, Icon: Truck, color: 'bg-[#0284C7]' },
  { key: 'received', label: JobStatus.Received, Icon: Inbox, color: 'bg-[#0369A1]' },
] as const;

export function JobStatusCards({ summary, failed }: { summary?: JobStatusSummary; failed: boolean }) {
  return (
    <section aria-label="Job status counts">
      {failed ? (
        <p role="alert" className="mb-2 text-sm text-red-600">Error loading job status counts</p>
      ) : !summary && (
        <p role="status" className="sr-only">Loading job status counts</p>
      )}
      <dl className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-6">
        {statusCards.map(({ key, label, Icon, color }) => (
          <StatCard
            key={key}
            label={label}
            icon={<Icon aria-hidden="true" className="h-4 w-4 text-white" />}
            iconClassName={color}
            testId={`job-status-${key}`}
            cardTestId="job-status-card"
            stat={failed ? { status: 'error' } : summary
              ? { status: 'data', value: summary[key] }
              : { status: 'loading' }}
          />
        ))}
      </dl>
    </section>
  );
}
