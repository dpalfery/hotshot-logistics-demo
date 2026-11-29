import { ClipboardList, Hourglass, Inbox, Truck, type LucideIcon } from 'lucide-react';
import { JobStatus, JobStatusSummary } from '@/types';

export type JobStatusCardsState =
  | { status: 'loading' }
  | { status: 'error' }
  | { status: 'data'; summary: JobStatusSummary };

interface StatusCardDefinition {
  status: JobStatus;
  label: string;
  color: string;
  Icon: LucideIcon;
  count: (summary: JobStatusSummary) => number;
}

const STATUS_CARDS: readonly StatusCardDefinition[] = [
  { status: JobStatus.Pending, label: 'Pending', color: '#3B82F6', Icon: Hourglass, count: s => s.pending },
  { status: JobStatus.Assigned, label: 'Assigned', color: '#0EA5E9', Icon: ClipboardList, count: s => s.assigned },
  { status: JobStatus.EnRoute, label: 'EnRoute', color: '#0284C7', Icon: Truck, count: s => s.enRoute },
  { status: JobStatus.Received, label: 'Received', color: '#0369A1', Icon: Inbox, count: s => s.received },
];

/**
 * The number of jobs in each status. The four cards share one request, so the group shows one loading
 * or error state, and a status with no jobs shows 0.
 */
export function JobStatusCards({ state }: { state: JobStatusCardsState }) {
  return (
    <section aria-label="Jobs by status" data-testid="job-status-cards">
      {state.status === 'error' && (
        <p role="alert" className="mb-4 text-sm text-red-600" data-testid="job-status-error">
          Error loading job status counts
        </p>
      )}
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-6">
        {STATUS_CARDS.map(({ status, label, color, Icon, count }) => (
          <div key={status} className="bg-white p-6 rounded-lg shadow" data-testid={`job-status-card-${status}`}>
            <div className="flex items-center">
              <div className="flex-shrink-0">
                <div
                  className="w-8 h-8 rounded-md flex items-center justify-center"
                  style={{ backgroundColor: color }}
                  data-testid={`job-status-badge-${status}`}
                >
                  <Icon className="h-5 w-5 text-white" aria-hidden="true" data-testid={`job-status-icon-${status}`} />
                </div>
              </div>
              <div className="ml-4">
                <dt className="text-sm font-medium text-gray-500 truncate">{label}</dt>
                {state.status === 'loading' && (
                  <dd className="mt-1 h-8 w-12 animate-pulse rounded bg-gray-200" data-testid={`job-status-loading-${status}`} />
                )}
                {state.status === 'error' && (
                  <dd className="text-sm font-medium text-red-600">Failed to load</dd>
                )}
                {state.status === 'data' && (
                  <dd className="text-2xl font-semibold text-gray-900" data-testid={`job-status-count-${status}`}>
                    {count(state.summary)}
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
