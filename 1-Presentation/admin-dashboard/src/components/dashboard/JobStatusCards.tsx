import { ClipboardList, Hourglass, Inbox, Truck } from 'lucide-react';
import { JobStatusSummary } from '@/types';

export type JobStatusSummaryState =
  | { status: 'loading' }
  | { status: 'error' }
  | { status: 'data'; summary: JobStatusSummary };

const statuses = [
  {
    key: 'pending',
    label: 'Pending',
    color: '#3B82F6',
    Icon: Hourglass
  },
  {
    key: 'assigned',
    label: 'Assigned',
    color: '#0EA5E9',
    Icon: ClipboardList
  },
  {
    key: 'enRoute',
    label: 'EnRoute',
    color: '#0284C7',
    Icon: Truck
  },
  {
    key: 'received',
    label: 'Received',
    color: '#0369A1',
    Icon: Inbox
  }
] as const;

export function JobStatusCards({
  state,
  refreshing = false
}: {
  state: JobStatusSummaryState;
  refreshing?: boolean;
}) {
  return (
    <div
      data-testid="job-status-summary"
      aria-busy={state.status === 'loading' || refreshing}
    >
      {state.status === 'error' && (
        <p role="alert" className="mb-3 text-sm text-red-600">
          Error loading job status counts
        </p>
      )}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-6">
        {statuses.map(({ key, label, color, Icon }) => (
          <div
            key={key}
            className="bg-white p-6 rounded-lg shadow"
            data-testid="job-status-card"
          >
            <div className="flex items-center">
              <div className="flex-shrink-0">
                <div
                  className="w-8 h-8 rounded-md flex items-center justify-center"
                  style={{ backgroundColor: color }}
                  data-testid="job-status-icon-badge"
                >
                  <Icon aria-hidden="true" className="h-4 w-4 text-white" />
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
                  <dd
                    className="text-2xl font-semibold text-gray-900"
                    data-testid={`job-status-count-${key.toLowerCase()}`}
                  >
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
