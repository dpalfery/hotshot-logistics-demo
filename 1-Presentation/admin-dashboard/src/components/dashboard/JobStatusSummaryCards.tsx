import { ClipboardList, Hourglass, Inbox, LucideIcon, Truck } from 'lucide-react';
import { JobStatusSummary } from '@/types';

interface StatusCardDefinition {
  key: keyof JobStatusSummary;
  label: string;
  icon: LucideIcon;
  color: string;
}

const STATUS_CARDS: readonly StatusCardDefinition[] = [
  { key: 'pending', label: 'Pending', icon: Hourglass, color: '#3B82F6' },
  { key: 'assigned', label: 'Assigned', icon: ClipboardList, color: '#0EA5E9' },
  { key: 'enRoute', label: 'EnRoute', icon: Truck, color: '#0284C7' },
  { key: 'received', label: 'Received', icon: Inbox, color: '#0369A1' },
];

export type JobStatusSummaryState =
  | { status: 'loading' }
  | { status: 'error' }
  | { status: 'data'; summary: JobStatusSummary };

export function JobStatusSummaryCards({ state }: { state: JobStatusSummaryState }) {
  return (
    <section aria-labelledby="job-status-summary-heading">
      <h2 id="job-status-summary-heading" className="sr-only">Jobs by status</h2>
      {state.status === 'error' && (
        <p role="alert" className="mb-3 text-sm text-red-600">Error loading job status counts</p>
      )}
      <div
        className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-6"
        data-testid="job-status-summary"
      >
        {STATUS_CARDS.map(({ key, label, icon: Icon, color }) => (
          <div className="bg-white p-6 rounded-lg shadow" data-testid="stats-card" key={key}>
            <div className="flex items-center">
              <div className="flex-shrink-0">
                <div
                  className="w-8 h-8 rounded-md flex items-center justify-center"
                  style={{ backgroundColor: color }}
                  data-testid={`status-icon-${key}`}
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
                    data-testid={`metric-status-${key}`}
                  >
                    {state.summary[key]}
                  </dd>
                )}
              </div>
            </div>
          </div>
        ))}
      </div>
    </section>
  );
}
