import type { LucideIcon } from 'lucide-react';
import { ClipboardList, Hourglass, Inbox, Truck } from 'lucide-react';
import { JobStatus, JobStatusCounts } from '@/types';

export type JobStatusCardsState =
  | { status: 'loading' }
  | { status: 'error' }
  | { status: 'data'; counts: JobStatusCounts };

interface JobStatusCardConfig {
  status: JobStatus;
  countKey: keyof JobStatusCounts;
  badgeClassName: string;
  iconName: string;
  Icon: LucideIcon;
}

const JOB_STATUS_CARDS: readonly JobStatusCardConfig[] = [
  {
    status: JobStatus.Pending,
    countKey: 'pending',
    badgeClassName: 'bg-job-pending',
    iconName: 'Hourglass',
    Icon: Hourglass,
  },
  {
    status: JobStatus.Assigned,
    countKey: 'assigned',
    badgeClassName: 'bg-job-assigned',
    iconName: 'ClipboardList',
    Icon: ClipboardList,
  },
  {
    status: JobStatus.EnRoute,
    countKey: 'enRoute',
    badgeClassName: 'bg-job-en-route',
    iconName: 'Truck',
    Icon: Truck,
  },
  {
    status: JobStatus.Received,
    countKey: 'received',
    badgeClassName: 'bg-job-received',
    iconName: 'Inbox',
    Icon: Inbox,
  },
];

interface JobStatusCardsProps {
  state: JobStatusCardsState;
}

/**
 * Displays the four platform job status counts as a group using the same visual language as
 * `StatCard`, isolating its loading and error states from the rest of the dashboard overview.
 */
export function JobStatusCards({ state }: JobStatusCardsProps) {
  return (
    <div className="space-y-2">
      {state.status === 'error' && (
        <p role="alert" className="text-sm text-red-600" data-testid="job-status-error">
          Error loading job status counts
        </p>
      )}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-6" data-testid="job-status-cards">
        {JOB_STATUS_CARDS.map(({ status, countKey, badgeClassName, iconName, Icon }) => (
          <div
            key={status}
            className="bg-white p-6 rounded-lg shadow"
            data-testid={`job-status-card-${status}`}
          >
            <div className="flex items-center">
              <div className="flex-shrink-0">
                <div
                  className={`w-8 h-8 ${badgeClassName} rounded-md flex items-center justify-center`}
                  data-testid={`job-status-badge-${status}`}
                >
                  <Icon className="w-5 h-5 text-white" aria-hidden="true" data-icon={iconName} />
                </div>
              </div>
              <div className="ml-4">
                <dt className="text-sm font-medium text-gray-500 truncate">{status}</dt>
                {state.status === 'loading' && (
                  <dd
                    className="mt-1 h-8 w-12 animate-pulse rounded bg-gray-200"
                    data-testid="job-status-loading"
                  />
                )}
                {state.status === 'error' && (
                  <dd className="text-sm font-medium text-red-600">Failed to load</dd>
                )}
                {state.status === 'data' && (
                  <dd
                    className="text-2xl font-semibold text-gray-900"
                    data-testid={`job-status-count-${status}`}
                  >
                    {state.counts[countKey]}
                  </dd>
                )}
              </div>
            </div>
          </div>
        ))}
      </div>
    </div>
  );
}
