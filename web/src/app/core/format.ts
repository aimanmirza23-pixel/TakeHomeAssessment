import { ClaimStatus, ClaimType } from './models';

export function money(amount: number, currency: string): string {
  return new Intl.NumberFormat('en-SG', {
    style: 'currency',
    currency,
    maximumFractionDigits: 0,
  }).format(amount);
}

export function number(value: number): string {
  return new Intl.NumberFormat('en-SG').format(value);
}

export function shortDate(value: string): string {
  return new Intl.DateTimeFormat('en-GB', {
    day: '2-digit',
    month: 'short',
    year: 'numeric',
  }).format(new Date(value));
}

export function dateTime(value: string): string {
  return new Intl.DateTimeFormat('en-GB', {
    day: '2-digit',
    month: 'short',
    hour: '2-digit',
    minute: '2-digit',
  }).format(new Date(value));
}

export function relativeDays(value: string): string {
  const days = Math.max(0, Math.floor((Date.now() - new Date(value).getTime()) / 86_400_000));

  if (days === 0) {
    return 'Today';
  }
  if (days === 1) {
    return '1 day ago';
  }
  return `${days} days ago`;
}

export function statusClass(status: ClaimStatus): string {
  switch (status) {
    case 'Submitted':
      return 'is-submitted';
    case 'UnderReview':
      return 'is-review';
    case 'InformationRequested':
      return 'is-info';
    case 'Assessed':
      return 'is-assessed';
    case 'Settled':
      return 'is-settled';
    case 'Rejected':
      return 'is-rejected';
  }
}

export function statusLabel(status: ClaimStatus): string {
  switch (status) {
    case 'Submitted':
      return 'Submitted';
    case 'UnderReview':
      return 'Under review';
    case 'InformationRequested':
      return 'Information needed';
    case 'Assessed':
      return 'Assessed';
    case 'Settled':
      return 'Settled';
    case 'Rejected':
      return 'Rejected';
  }
}

export function typeLabel(type: ClaimType): string {
  return type === 'Motor' ? 'Motor' : 'Property';
}

export function initials(name: string): string {
  return name
    .split(' ')
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0]?.toUpperCase() ?? '')
    .join('');
}

export function openInformationRequests(
  requests: { isOpen: boolean }[],
): number {
  return requests.filter((request) => request.isOpen).length;
}
