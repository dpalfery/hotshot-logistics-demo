export type StatValue =
  | { status: 'loading' }
  | { status: 'error' }
  | { status: 'data'; value: number };

import type { ReactNode } from 'react';

interface StatCardProps {
  label: string;
  /** The badge content: a letter, or an icon drawn in white. */
  icon: ReactNode;
  iconClassName: string;
  testId: string;
  stat: StatValue;
  /** Tells a group of cards apart from the headline metrics in tests. */
  cardTestId?: string;
}

/** One statistic. It shows its own loading, error or data state, so it never waits for another card. */
export function StatCard({ label, icon, iconClassName, testId, stat, cardTestId = 'stats-card' }: StatCardProps) {
  return (
    <div className="bg-white p-6 rounded-lg shadow" data-testid={cardTestId}>
      <div className="flex items-center">
        <div className="flex-shrink-0">
          <div
            className={`w-8 h-8 ${iconClassName} rounded-md flex items-center justify-center`}
            data-testid={`${testId}-badge`}
          >
            {typeof icon === 'string' ? <span className="text-white text-sm font-bold">{icon}</span> : icon}
          </div>
        </div>
        <div className="ml-4">
          <dt className="text-sm font-medium text-gray-500 truncate">{label}</dt>
          {stat.status === 'loading' && (
            <dd className="h-8 w-12 animate-pulse rounded bg-gray-200" data-testid="loading-spinner" />
          )}
          {stat.status === 'error' && (
            <dd className="text-sm font-medium text-red-600">Failed to load</dd>
          )}
          {stat.status === 'data' && (
            <dd className="text-2xl font-semibold text-gray-900" data-testid={testId}>{stat.value}</dd>
          )}
        </div>
      </div>
    </div>
  );
}
