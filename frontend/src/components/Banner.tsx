import { useEffect, useRef, type ReactNode } from 'react';

type Tone = 'success' | 'info' | 'error';

const toneClasses: Record<Tone, string> = {
  success: 'border-l-nhs-green',
  info: 'border-l-nhs-blue',
  error: 'border-l-nhs-red',
};

/** Notification banner. Takes focus when shown so screen reader users hear the outcome. */
export function Banner({ tone = 'info', title, children, focus = false }: { tone?: Tone; title: string; children?: ReactNode; focus?: boolean }) {
  const ref = useRef<HTMLDivElement>(null);
  useEffect(() => {
    if (focus) ref.current?.focus();
  }, [focus]);

  return (
    <div
      ref={ref}
      tabIndex={-1}
      role={tone === 'error' ? 'alert' : 'status'}
      className={`card mb-6 border-l-8 ${toneClasses[tone]}`}
    >
      <h2 className="text-lg font-bold">{title}</h2>
      {children && <div className="mt-1">{children}</div>}
    </div>
  );
}
