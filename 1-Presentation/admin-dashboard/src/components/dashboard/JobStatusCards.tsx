import { ClipboardList, Hourglass, Inbox, Truck } from 'lucide-react';
import type { JobStatusCounts } from '@/services/job-status-counts';
import { StatCard, StatValue } from './StatCard';

const cards = [
  { key: 'pending', label: 'Pending', Icon: Hourglass, color: 'bg-[#3B82F6]' },
  { key: 'assigned', label: 'Assigned', Icon: ClipboardList, color: 'bg-[#0EA5E9]' },
  { key: 'enRoute', label: 'EnRoute', Icon: Truck, color: 'bg-[#0284C7]' },
  { key: 'received', label: 'Received', Icon: Inbox, color: 'bg-[#0369A1]' },
] as const;

export const STAT_GRID = 'grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-6';

export function JobStatusCards({ counts, failed }: { counts?: JobStatusCounts; failed: boolean }) {
  return (
    <section aria-label="Job status counts" aria-busy={!counts && !failed}>
      {failed && <p role="alert" className="mb-2 text-sm text-red-600">Error loading job status counts</p>}
      <dl className={STAT_GRID}>
        {cards.map(({ key, label, Icon, color }) => {
          const stat: StatValue = failed ? { status: 'error' }
            : counts ? { status: 'data', value: counts[key] }
            : { status: 'loading' };
          return (
            <StatCard key={key} label={label} iconClassName={color} testId={`status-count-${key}`}
              stat={stat} icon={<Icon aria-hidden="true" className="h-4 w-4 text-white" />} />
          );
        })}
      </dl>
    </section>
  );
}
