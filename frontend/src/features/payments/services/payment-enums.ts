import type {
  PaymentMethod,
  PaymentStatus,
  StripeCheckoutState
} from '../types/payment.types';

/**
 * The API stores and returns these enums as their PascalCase specification
 * labels (`"Cash"`, `"Paid"`), not as the lower-case UI values. Every request
 * body, filter value and response passes through this module, so the casing is
 * converted in one place.
 */
export const API_PAYMENT_METHODS = ['Cash', 'Card', 'Stripe'] as const;
export type ApiPaymentMethod = (typeof API_PAYMENT_METHODS)[number];

export const API_STRIPE_CHECKOUT_STATES = [
  'NotCreated',
  'Creating',
  'Open',
  'Failed',
  'Expired',
  'Completed'
] as const;
export type ApiStripeCheckoutState = (typeof API_STRIPE_CHECKOUT_STATES)[number];

export const API_PAYMENT_STATUSES = ['Pending', 'Partial', 'Paid'] as const;
export type ApiPaymentStatus = (typeof API_PAYMENT_STATUSES)[number];

const METHOD_TO_API: Readonly<Record<PaymentMethod, ApiPaymentMethod>> = {
  cash: 'Cash',
  card: 'Card',
  stripe: 'Stripe'
};

const METHOD_FROM_API: Readonly<Record<ApiPaymentMethod, PaymentMethod>> = {
  Cash: 'cash',
  Card: 'card',
  Stripe: 'stripe'
};

const CHECKOUT_STATE_FROM_API: Readonly<
  Record<ApiStripeCheckoutState, StripeCheckoutState>
> = {
  NotCreated: 'notCreated',
  Creating: 'creating',
  Open: 'open',
  Failed: 'failed',
  Expired: 'expired',
  Completed: 'completed'
};

const STATUS_TO_API: Readonly<Record<PaymentStatus, ApiPaymentStatus>> = {
  pending: 'Pending',
  partial: 'Partial',
  paid: 'Paid'
};

const STATUS_FROM_API: Readonly<Record<ApiPaymentStatus, PaymentStatus>> = {
  Pending: 'pending',
  Partial: 'partial',
  Paid: 'paid'
};

export function toApiPaymentMethod(value: PaymentMethod): ApiPaymentMethod {
  return METHOD_TO_API[value];
}

export function toApiPaymentStatus(value: PaymentStatus): ApiPaymentStatus {
  return STATUS_TO_API[value];
}

export function fromApiPaymentMethod(value: ApiPaymentMethod): PaymentMethod {
  return METHOD_FROM_API[value];
}

export function fromApiPaymentStatus(value: ApiPaymentStatus): PaymentStatus {
  return STATUS_FROM_API[value];
}

export function isApiPaymentMethod(value: unknown): value is ApiPaymentMethod {
  return (
    typeof value === 'string' &&
    (API_PAYMENT_METHODS as readonly string[]).includes(value)
  );
}

export function isApiPaymentStatus(value: unknown): value is ApiPaymentStatus {
  return (
    typeof value === 'string' &&
    (API_PAYMENT_STATUSES as readonly string[]).includes(value)
  );
}

export function fromApiStripeCheckoutState(
  value: ApiStripeCheckoutState
): StripeCheckoutState {
  return CHECKOUT_STATE_FROM_API[value];
}

export function isApiStripeCheckoutState(value: unknown): value is ApiStripeCheckoutState {
  return (
    typeof value === 'string' &&
    (API_STRIPE_CHECKOUT_STATES as readonly string[]).includes(value)
  );
}
