import { ClipboardList, Hourglass, Inbox, Truck, type LucideIcon } from 'lucide-react';
import { JobStatusSummary } from '@/types';

export type JobStatusSummaryState =
  | { status: 'loading' }
  | { status: 'error' }
  | { status: 'data'; summary: JobStatusSummary };

interface StatusCardDefinition {
  label: string;
  color: string;
  icon: LucideIcon;
  iconName: string;
  count: (summary: JobStatusSummary) => number;
  testId: string;
}

const STATUS_CARDS: readonly StatusCardDefinition[] = [
  {
    label: 'Pending',
    color: '#3B82F6',
    icon: Hourglass,
    iconName: 'hourglass',
    count: summary => summary.pending,
    testId: 'job-status-pending'
  },
  {
    label: 'Assigned',
    color: '#0EA5E9',
    icon: ClipboardList,
    iconName: 'clipboard-list',
    count: summary => summary.assigned,
    testId: 'job-status-assigned'
  },
  {
    label: 'EnRoute',
    color: '#0284C7',
    icon: Truck,
    iconName: 'truck',
    count: summary => summary.enRoute,
    testId: 'job-status-en-route'
  },
  {
    label: 'Received',
    color: '#0369A1',
    icon: Inbox,
    iconName: 'inbox',
    count: summary => summary.received,
    testId: 'job-status-received'
  }
];

export function JobStatusSummaryCards({ state }: { state: JobStatusSummaryState }) {
  if (state.status === 'error') {
    return (
      <div className="bg-white p-6 rounded-lg shadow" data-testid="job-status-summary">
        <p role="alert" className="text-sm font-medium text-red-600" data-testid="job-status-summary-error">
          Error loading job status counts
        </p>
      </div>
    );
  }

  return (
    <section data-testid="job-status-summary" aria-label="Job counts by status">
      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-6">
        {STATUS_CARDS.map(({ label, color, icon: Icon, iconName, count, testId }) => (
          <div
            className="bg-white p-6 rounded-lg shadow"
            data-testid="job-status-summary-card"
            key={label}
          >
            <div className="flex items-center">
              <div className="flex-shrink-0">
                <div
                  className="w-8 h-8 rounded-md flex items-center justify-center"
                  data-status-color
                  style={{ backgroundColor: color }}
                >
                  <Icon className="h-5 w-5 text-white" data-lucide={iconName} aria-hidden="true" />
                </div>
              </div>
              <div className="ml-4">
                <dt className="text-sm font-medium text-gray-500 truncate">{label}</dt>
                {state.status === 'loading' ? (
                  <dd
                    className="mt-1 h-8 w-12 animate-pulse rounded bg-gray-200"
                    data-testid="job-status-summary-loading"
                  />
                ) : (
                  <dd className="text-2xl font-semibold text-gray-900" data-testid={testId}>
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
