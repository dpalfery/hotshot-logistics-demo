'use client';

import { ClipboardList, Hourglass, Inbox, Truck } from 'lucide-react';
import type { JobStatusCounts } from '@/types';
import { useJobStatusCounts } from '@/lib/useJobStatusCounts';
import { STAT_CARD_GRID_CLASS_NAME, StatCard, type StatValue } from './StatCard';

const STATUS_CARDS = [
  { key: 'pending', label: 'Pending', color: 'bg-[#3B82F6]', icon: Hourglass },
  { key: 'assigned', label: 'Assigned', color: 'bg-[#0EA5E9]', icon: ClipboardList },
  { key: 'enRoute', label: 'EnRoute', color: 'bg-[#0284C7]', icon: Truck },
  { key: 'received', label: 'Received', color: 'bg-[#0369A1]', icon: Inbox },
] as const;

export function JobStatusCounts() {
  const state = useJobStatusCounts();
  const value = (counts: JobStatusCounts, key: keyof JobStatusCounts): StatValue => ({
    status: 'data',
    value: counts[key],
  });

  return (
    <section role="group" aria-label="Job status counts">
      {state.status === 'error' && (
        <p role="alert" className="mb-3 text-sm text-red-600">Error loading job status counts</p>
      )}
      <div className={STAT_CARD_GRID_CLASS_NAME}>
        {STATUS_CARDS.map(card => (
          <StatCard
            key={card.key}
            label={card.label}
            icon={card.icon}
            iconClassName={card.color}
            testId={`metric-status-${card.key}`}
            stat={state.status === 'data' ? value(state.counts, card.key) : { status: state.status }}
          />
        ))}
      </div>
    </section>
  );
}
