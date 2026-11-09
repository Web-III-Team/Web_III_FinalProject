export function safeCallback(value: string, expected: string): string {
  const target = new URL(value);
  const registered = new URL(expected);
  if (target.origin !== registered.origin || target.pathname !== registered.pathname ||
      target.username || target.password || target.hash) {
    throw new Error('Unexpected sign-in destination.');
  }
  return target.href;
}
