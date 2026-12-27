import { ClipboardList, Hourglass, Inbox, Truck } from 'lucide-react';
import type { JobStatusCounts } from '@/types';
import { STAT_CARD_GRID, StatCard } from './StatCard';

const statuses = [
  { key: 'pending', label: 'Pending', badge: 'bg-[#3B82F6]', Icon: Hourglass },
  { key: 'assigned', label: 'Assigned', badge: 'bg-[#0EA5E9]', Icon: ClipboardList },
  { key: 'enRoute', label: 'EnRoute', badge: 'bg-[#0284C7]', Icon: Truck },
  { key: 'received', label: 'Received', badge: 'bg-[#0369A1]', Icon: Inbox },
] as const;

export function JobStatusCountCards({ counts, failed }: { counts?: JobStatusCounts; failed: boolean }) {
  return (
    <section aria-label="Job status counts" aria-busy={!counts && !failed} data-testid="job-status-counts">
      {failed && <p role="alert" className="mb-3 text-sm text-red-600">Error loading job status counts</p>}
      <dl className={STAT_CARD_GRID}>
        {statuses.map(({ key, label, badge, Icon }) => (
          <StatCard
            key={key}
            label={label}
            iconClassName={badge}
            icon={<Icon aria-hidden="true" className="h-4 w-4 text-white" />}
            testId={`job-status-count-${key}`}
            stat={failed ? { status: 'error' } : counts ? { status: 'data', value: counts[key] } : { status: 'loading' }}
          />
        ))}
      </dl>
    </section>
  );
}
