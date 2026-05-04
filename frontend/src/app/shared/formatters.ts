export function addMinutes(date: Date, minutes: number): Date {
  return new Date(date.getTime() + minutes * 60_000);
}

export function roundUpToStep(date: Date, stepMinutes: number): Date {
  const step = stepMinutes * 60_000;
  return new Date(Math.ceil(date.getTime() / step) * step);
}

export function formatPrice(value: number | { $numberDecimal: string }): string {
  const numberValue = typeof value === 'object' ? Number(value.$numberDecimal) : Number(value);
  return new Intl.NumberFormat('hu-HU', {
    style: 'currency',
    currency: 'HUF',
    maximumFractionDigits: 0
  }).format(numberValue || 0);
}
