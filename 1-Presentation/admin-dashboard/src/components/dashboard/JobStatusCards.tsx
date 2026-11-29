import { ClipboardList, Hourglass, Inbox, LucideIcon, Truck } from 'lucide-react';
import { JobStatus, JobStatusSummary } from '@/types';

export type JobStatusCardsState =
  | { status: 'loading' }
  | { status: 'error' }
  | { status: 'data'; summary: JobStatusSummary };

interface StatusCardConfig {
  key: keyof JobStatusSummary;
  label: JobStatus;
  color: string;
  Icon: LucideIcon;
  testId: string;
}

const STATUS_CARD_CONFIGS: readonly StatusCardConfig[] = [
  {
    key: 'pending',
    label: JobStatus.Pending,
    color: '#3B82F6',
    Icon: Hourglass,
    testId: 'status-count-pending',
  },
  {
    key: 'assigned',
    label: JobStatus.Assigned,
    color: '#0EA5E9',
    Icon: ClipboardList,
    testId: 'status-count-assigned',
  },
  {
    key: 'enRoute',
    label: JobStatus.EnRoute,
    color: '#0284C7',
    Icon: Truck,
    testId: 'status-count-enroute',
  },
  {
    key: 'received',
    label: JobStatus.Received,
    color: '#0369A1',
    Icon: Inbox,
    testId: 'status-count-received',
  },
];

/**
 * Displays the four job status counts in a grid matching the headline metric cards.
 */
export function JobStatusCards({ state }: { state: JobStatusCardsState }) {
  return (
    <div className="space-y-3" data-testid="job-status-cards-section">
      {state.status === 'error' && (
        <p role="alert" className="text-sm text-red-600">
          Error loading job status counts
        </p>
      )}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-6" data-testid="job-status-cards-container">
        {STATUS_CARD_CONFIGS.map(({ key, label, color, Icon, testId }) => (
          <div key={label} className="bg-white p-6 rounded-lg shadow" data-testid="job-status-card">
            <div className="flex items-center">
              <div className="flex-shrink-0">
                <div
                  className="w-8 h-8 rounded-md flex items-center justify-center"
                  style={{ backgroundColor: color }}
                  data-testid={`status-badge-${key}`}
                >
                  <Icon className="w-4 h-4 text-white" aria-hidden="true" />
                </div>
              </div>
              <div className="ml-4">
                <dt className="text-sm font-medium text-gray-500 truncate">{label}</dt>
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
                  <dd className="text-2xl font-semibold text-gray-900" data-testid={testId}>
                    {state.summary[key]}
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
