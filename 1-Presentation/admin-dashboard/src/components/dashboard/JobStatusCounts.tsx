import { Clipboard, Hourglass, Inbox, Truck } from 'lucide-react';
import { JobStatus } from '@/types';
import type { StatValue } from './StatCard';
import { StatCard } from './StatCard';

const STATUS_CARDS = {
  [JobStatus.Pending]: { icon: Hourglass, iconClassName: 'bg-blue-600' },
  [JobStatus.Assigned]: { icon: Clipboard, iconClassName: 'bg-cyan-700' },
  [JobStatus.EnRoute]: { icon: Truck, iconClassName: 'bg-teal-700' },
  [JobStatus.Received]: { icon: Inbox, iconClassName: 'bg-sky-600' },
};

export interface JobStatusCountValue {
  status: JobStatus;
  stat: StatValue;
}

export function JobStatusCounts({ counts }: { counts: JobStatusCountValue[] }) {
  return (
    <section role="group" aria-label="Job status counts">
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-6">
        {counts.map(({ status, stat }) => {
          const { icon: Icon, iconClassName } = STATUS_CARDS[status];
          return (
            <StatCard
              key={status}
              label={status}
              icon={<Icon aria-label={status} className="h-5 w-5 text-white" strokeWidth={2} />}
              iconClassName={iconClassName}
              testId={`status-count-${status}`}
              stat={stat}
            />
          );
        })}
      </div>
    </section>
  );
}
