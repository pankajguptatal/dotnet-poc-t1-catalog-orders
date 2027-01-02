// Created once and reused: building an Intl formatter is slow compared with calling it.
const inrFormatter = new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' });

export function Money({ amount }: { amount: number }) {
  return <span className="money">{inrFormatter.format(amount)}</span>;
}
