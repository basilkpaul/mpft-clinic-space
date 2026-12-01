import { describe, expect, it } from 'vitest';
import { formatDateTime, formatRange } from './format';

describe('UK date formatting', () => {
  it('shows winter times in GMT', () => {
    expect(formatDateTime('2027-01-15T09:00:00Z')).toBe('Fri 15 Jan 2027, 09:00');
  });

  it('shows summer times in BST (UTC+1)', () => {
    expect(formatDateTime('2027-07-01T08:00:00Z')).toBe('Thu 1 Jul 2027, 09:00');
  });

  it('collapses a same-day range', () => {
    expect(formatRange('2027-01-15T09:00:00Z', '2027-01-15T12:30:00Z')).toBe('Fri 15 Jan 2027, 09:00 – 12:30');
  });

  it('shows both dates for a multi-day range', () => {
    expect(formatRange('2027-01-15T09:00:00Z', '2027-01-16T12:00:00Z')).toBe('Fri 15 Jan 2027, 09:00 – Sat 16 Jan 2027, 12:00');
  });
});
