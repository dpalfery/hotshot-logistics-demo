import {
  ClipboardList,
  Hourglass,
  Inbox,
  Truck,
} from 'lucide-react';
import { JobStatusSummary } from '@/types';

export type JobStatusSummaryState =
  | { status: 'loading' }
  | { status: 'error' }
  | { status: 'data'; summary: JobStatusSummary };

const STATUS_CONFIG = [
  {
    key: 'pending',
    label: 'Pending',
    testId: 'job-status-pending',
    Icon: Hourglass,
    badgeClassName: 'bg-[#3B82F6]',
  },
  {
    key: 'assigned',
    label: 'Assigned',
    testId: 'job-status-assigned',
    Icon: ClipboardList,
    badgeClassName: 'bg-[#0EA5E9]',
  },
  {
    key: 'enRoute',
    label: 'EnRoute',
    testId: 'job-status-enroute',
    Icon: Truck,
    badgeClassName: 'bg-[#0284C7]',
  },
  {
    key: 'received',
    label: 'Received',
    testId: 'job-status-received',
    Icon: Inbox,
    badgeClassName: 'bg-[#0369A1]',
  },
] as const;

export function JobStatusSummaryCards({ state }: { state: JobStatusSummaryState }) {
  return (
    <section data-testid="job-status-summary" aria-labelledby="job-status-summary-heading">
      <h2 id="job-status-summary-heading" className="sr-only">Job status counts</h2>
      {state.status === 'error' && (
        <p role="alert" className="rounded-lg bg-white p-6 text-sm text-red-600 shadow">
          Error loading job status counts
        </p>
      )}
      {state.status === 'loading' && (
        <div
          className="grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-4"
          data-testid="job-status-summary-loading"
        >
          {STATUS_CONFIG.map(status => (
            <div key={status.key} className="bg-white p-6 rounded-lg shadow">
              <div className="h-12 animate-pulse rounded bg-gray-100" />
            </div>
          ))}
        </div>
      )}
      {state.status === 'data' && (
        <div className="grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-4">
          {STATUS_CONFIG.map(({ key, label, testId, Icon, badgeClassName }) => (
            <div
              key={key}
              className="bg-white p-6 rounded-lg shadow"
              data-testid="job-status-card"
            >
              <div className="flex items-center">
                <div
                  className={`w-8 h-8 ${badgeClassName} rounded-md flex items-center justify-center`}
                  data-testid="status-icon"
                >
                  <Icon className="h-5 w-5 text-white" aria-hidden="true" />
                </div>
                <div className="ml-4" data-testid={testId}>
                  <dt className="text-sm font-medium text-gray-500 truncate">{label}</dt>
                  <dd className="text-2xl font-semibold text-gray-900">{state.summary[key]}</dd>
                </div>
              </div>
            </div>
          ))}
        </div>
      )}
    </section>
  );
}
