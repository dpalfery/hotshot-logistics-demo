import {
  ClipboardList,
  Hourglass,
  Inbox,
  LucideIcon,
  Truck,
} from 'lucide-react';
import { JobStatusSummary } from '@/types';

export type JobStatusSummaryState =
  | { status: 'loading' }
  | { status: 'error' }
  | { status: 'data'; summary: JobStatusSummary };

interface StatusDefinition {
  label: string;
  color: string;
  icon: LucideIcon;
  key: keyof JobStatusSummary;
  testId: string;
}

const statuses: readonly StatusDefinition[] = [
  { label: 'Pending', color: '#3B82F6', icon: Hourglass, key: 'pending', testId: 'status-count-pending' },
  { label: 'Assigned', color: '#0EA5E9', icon: ClipboardList, key: 'assigned', testId: 'status-count-assigned' },
  { label: 'EnRoute', color: '#0284C7', icon: Truck, key: 'enRoute', testId: 'status-count-enroute' },
  { label: 'Received', color: '#0369A1', icon: Inbox, key: 'received', testId: 'status-count-received' },
];

export function JobStatusCards({ state }: { state: JobStatusSummaryState }) {
  return (
    <section data-testid="job-status-cards">
      {state.status === 'error' && (
        <p role="alert" className="mb-3 text-sm text-red-600">
          Error loading job status counts
        </p>
      )}
      <div className="grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-4">
        {statuses.map(status => {
          const Icon = status.icon;
          return (
            <div
              key={status.key}
              className="bg-white p-6 rounded-lg shadow"
              data-testid="job-status-card"
            >
              <div className="flex items-center">
                <div
                  className="flex h-8 w-8 flex-shrink-0 items-center justify-center rounded-md"
                  style={{ backgroundColor: status.color }}
                >
                  <Icon aria-hidden="true" className="h-4 w-4 text-white" />
                </div>
                <div className="ml-4">
                  <dt className="text-sm font-medium text-gray-500 truncate">{status.label}</dt>
                  {state.status === 'loading' && (
                    <dd
                      className="mt-1 h-8 w-12 animate-pulse rounded bg-gray-200"
                      data-testid="status-summary-loading"
                    />
                  )}
                  {state.status === 'error' && (
                    <dd className="mt-1 text-sm font-medium text-red-600">Failed to load</dd>
                  )}
                  {state.status === 'data' && (
                    <dd
                      className="text-2xl font-semibold text-gray-900"
                      data-testid={status.testId}
                    >
                      {state.summary[status.key]}
                    </dd>
                  )}
                </div>
              </div>
            </div>
          );
        })}
      </div>
    </section>
  );
}
