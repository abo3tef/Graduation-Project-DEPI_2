'use client';

import {useState} from 'react';
import {useTranslations} from 'next-intl';
import type {StripeCheckoutLink} from '../types/payment.types';
import {DialogShell} from './DialogShell';

type StripeCheckoutLinkDialogProps = {
  link: StripeCheckoutLink | null;
  onClose: () => void;
};

export function StripeCheckoutLinkDialog({
  link,
  onClose
}: StripeCheckoutLinkDialogProps) {
  const t = useTranslations('Payments.checkoutLink');
  const [copyFailed, setCopyFailed] = useState(false);
  const [copied, setCopied] = useState(false);

  async function copyLink() {
    if (!link) {
      return;
    }

    try {
      await navigator.clipboard.writeText(link.checkoutUrl);
      setCopied(true);
      setCopyFailed(false);
    } catch {
      setCopied(false);
      setCopyFailed(true);
    }
  }

  return (
    <DialogShell
      open={link !== null}
      onClose={onClose}
      title={t('title')}
      description={t('description')}
      closeLabel={t('close')}
    >
      {link ? (
        <div className="grid gap-4">
          {copyFailed ? (
            <p role="alert" className="text-sm text-red-400">
              {t('copyFailed')}
            </p>
          ) : null}
          {copied ? (
            <p role="status" className="text-sm text-brand">
              {t('copied')}
            </p>
          ) : null}
          <label className="grid gap-1.5 text-xs font-semibold text-foreground">
            {t('linkLabel')}
            <input
              readOnly
              value={link.checkoutUrl}
              dir="ltr"
              onFocus={(event) => event.currentTarget.select()}
              className="min-h-11 w-full rounded-xl border border-border bg-background px-3 text-start text-xs text-foreground"
            />
          </label>
          <p className="text-xs text-muted">{t('expiry')}</p>
          <div className="flex justify-end gap-2">
            <button
              type="button"
              onClick={onClose}
              className="inline-flex h-11 items-center justify-center rounded-xl border border-border px-4 text-sm font-semibold text-foreground"
            >
              {t('close')}
            </button>
            <button
              type="button"
              onClick={() => void copyLink()}
              className="inline-flex h-11 items-center justify-center rounded-xl bg-brand px-4 text-sm font-bold text-[#06211f]"
            >
              {t('copy')}
            </button>
          </div>
        </div>
      ) : null}
    </DialogShell>
  );
}
