import { ClipboardList, Hourglass, Inbox, Truck, type LucideIcon } from 'lucide-react';
import { JobStatus, type JobStatusSummary } from '@/types';
import { StatCard, type StatValue } from './StatCard';

const cards: { label: JobStatus; field: keyof JobStatusSummary; icon: LucideIcon; color: string }[] = [
  { label: JobStatus.Pending, field: 'pending', icon: Hourglass, color: 'bg-[#3B82F6]' },
  { label: JobStatus.Assigned, field: 'assigned', icon: ClipboardList, color: 'bg-[#0EA5E9]' },
  { label: JobStatus.EnRoute, field: 'enRoute', icon: Truck, color: 'bg-[#0284C7]' },
  { label: JobStatus.Received, field: 'received', icon: Inbox, color: 'bg-[#0369A1]' },
];

type SummaryState =
  | { status: 'loading' }
  | { status: 'error' }
  | { status: 'data'; summary: JobStatusSummary };

export function JobStatusCards({ state }: { state: SummaryState }) {
  return (
    <section aria-label="Jobs by status" aria-busy={state.status === 'loading'}>
      {state.status === 'error' && (
        <p role="alert" className="mb-3 text-sm text-red-600">Could not load job status counts.</p>
      )}
      <dl className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-6">
        {cards.map(({ label, field, icon: Icon, color }) => {
          const stat: StatValue = state.status === 'data'
            ? { status: 'data', value: state.summary[field] }
            : state;
          return (
            <StatCard
              key={field}
              label={label}
              icon={<Icon aria-hidden="true" className="h-4 w-4 text-white" />}
              iconClassName={color}
              testId={`metric-status-${field}`}
              stat={stat}
            />
          );
        })}
      </dl>
    </section>
  );
}
