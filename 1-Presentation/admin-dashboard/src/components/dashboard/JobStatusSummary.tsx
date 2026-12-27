import { ClipboardList, Hourglass, Inbox, Truck, type LucideIcon } from 'lucide-react';
import { JobStatusSummary } from '@/types';

export type JobStatusSummaryState =
  | { status: 'loading' }
  | { status: 'error' }
  | { status: 'data'; summary: JobStatusSummary };

interface StatusCard {
  label: string;
  key: keyof JobStatusSummary;
  icon: LucideIcon;
  iconName: string;
  colour: string;
}

const STATUS_CARDS: readonly StatusCard[] = [
  { label: 'Pending', key: 'pending', icon: Hourglass, iconName: 'hourglass', colour: '#3B82F6' },
  { label: 'Assigned', key: 'assigned', icon: ClipboardList, iconName: 'clipboard-list', colour: '#0EA5E9' },
  { label: 'EnRoute', key: 'enRoute', icon: Truck, iconName: 'truck', colour: '#0284C7' },
  { label: 'Received', key: 'received', icon: Inbox, iconName: 'inbox', colour: '#0369A1' }
];

export function JobStatusSummaryCards({ state }: { state: JobStatusSummaryState }) {
  if (state.status === 'error') {
    return (
      <div className="bg-white p-6 rounded-lg shadow" data-testid="job-status-summary">
        <p role="alert" className="text-sm text-red-600">Error loading job status counts</p>
      </div>
    );
  }

  return (
    <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-6" data-testid="job-status-summary">
      {state.status === 'loading' && (
        <div className="contents" data-testid="job-status-summary-loading">
          {STATUS_CARDS.map(card => (
            <div key={card.key} className="bg-white p-6 rounded-lg shadow">
              <div className="h-12 animate-pulse rounded bg-gray-100" />
            </div>
          ))}
        </div>
      )}
      {state.status === 'data' && STATUS_CARDS.map(card => {
        const Icon = card.icon;
        return (
          <div
            key={card.key}
            className="bg-white p-6 rounded-lg shadow"
            data-testid={`job-status-${card.label.toLowerCase()}`}
          >
            <div className="flex items-center">
              <div className="flex-shrink-0">
                <div
                  className="w-8 h-8 rounded-md flex items-center justify-center"
                  style={{ backgroundColor: card.colour }}
                  data-testid="job-status-icon"
                  data-icon={card.iconName}
                >
                  <Icon aria-hidden="true" className="h-4 w-4 text-white" />
                </div>
              </div>
              <div className="ml-4">
                <dt className="text-sm font-medium text-gray-500 truncate">{card.label}</dt>
                <dd className="text-2xl font-semibold text-gray-900">{state.summary[card.key]}</dd>
              </div>
            </div>
          </div>
        );
      })}
    </div>
  );
}
