import {getTranslations} from 'next-intl/server';

export default async function StripeCheckoutCancelPage() {
  const t = await getTranslations('Payments.checkoutReturn');

  return (
    <main className="mx-auto flex min-h-screen w-full max-w-xl items-center px-4 py-10">
      <section className="w-full rounded-2xl border border-border bg-surface p-6 text-center">
        <h1 className="text-2xl font-bold text-foreground">{t('cancelTitle')}</h1>
        <p className="mt-3 text-sm text-muted">{t('cancelDescription')}</p>
      </section>
    </main>
  );
}
