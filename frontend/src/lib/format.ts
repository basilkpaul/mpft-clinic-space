const ukParts = new Intl.DateTimeFormat('en-GB', {
  timeZone: 'Europe/London',
  weekday: 'short',
  day: 'numeric',
  month: 'short',
  year: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
  hourCycle: 'h23',
});

const ukDayKey = new Intl.DateTimeFormat('en-CA', { timeZone: 'Europe/London', year: 'numeric', month: '2-digit', day: '2-digit' });

/** Built from parts so the output is identical across browsers/ICU versions (matches the email format). */
function partsOf(date: Date) {
  const parts = Object.fromEntries(ukParts.formatToParts(date).map((p) => [p.type, p.value]));
  return {
    date: `${parts.weekday} ${parts.day} ${parts.month} ${parts.year}`,
    time: `${parts.hour}:${parts.minute}`,
  };
}

const ukDateTime = {
  format: (date: Date) => {
    const p = partsOf(date);
    return `${p.date}, ${p.time}`;
  },
};
const ukTime = { format: (date: Date) => partsOf(date).time };

/** Formats a UTC ISO timestamp in UK local time, e.g. "Tue 1 Dec 2026, 09:00". */
export function formatDateTime(iso: string | null | undefined): string {
  if (!iso) return '';
  return ukDateTime.format(new Date(iso));
}

/** "Tue 1 Dec 2026, 09:00 – 12:00" when on the same day, otherwise both full timestamps. */
export function formatRange(startIso: string, endIso: string): string {
  const start = new Date(startIso);
  const end = new Date(endIso);
  if (ukDayKey.format(start) === ukDayKey.format(end)) {
    return `${ukDateTime.format(start)} – ${ukTime.format(end)}`;
  }
  return `${ukDateTime.format(start)} – ${ukDateTime.format(end)}`;
}

/** Converts a value from <input type="datetime-local"> (browser local time) to a UTC ISO string. */
export function localInputToIso(value: string): string {
  return new Date(value).toISOString();
}

/** Value for a datetime-local input's min attribute (current local time, minute precision). */
export function nowForDateTimeInput(now = new Date()): string {
  const local = new Date(now.getTime() - now.getTimezoneOffset() * 60_000);
  return local.toISOString().slice(0, 16);
}
