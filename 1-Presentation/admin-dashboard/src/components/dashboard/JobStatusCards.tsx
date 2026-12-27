import { ClipboardList, Hourglass, Inbox, Truck } from 'lucide-react';
import type { JobStatusSummary } from '@/types';
import { StatCard } from './StatCard';

const statuses = [
  { key: 'pending', label: 'Pending', badge: 'bg-[#3B82F6]', Icon: Hourglass },
  { key: 'assigned', label: 'Assigned', badge: 'bg-[#0EA5E9]', Icon: ClipboardList },
  { key: 'enRoute', label: 'EnRoute', badge: 'bg-[#0284C7]', Icon: Truck },
  { key: 'received', label: 'Received', badge: 'bg-[#0369A1]', Icon: Inbox },
] as const;

export function JobStatusCards({ summary, failed }: { summary?: JobStatusSummary; failed: boolean }) {
  return (
    <div role="group" aria-label="Jobs by status" aria-busy={!failed && !summary}>
      {failed ? (
        <p role="alert" className="text-sm text-red-600">Error loading job status counts</p>
      ) : (
        <dl className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-6">
          {statuses.map(({ key, label, badge, Icon }) => (
            <StatCard
              key={key}
              label={label}
              icon={<Icon aria-hidden="true" className="h-4 w-4 text-white" />}
              iconClassName={badge}
              testId={`status-count-${key}`}
              stat={summary ? { status: 'data', value: summary[key] } : { status: 'loading' }}
            />
          ))}
        </dl>
      )}
    </div>
  );
}
