// Replacement for water-ui/prewarm: there is no engine to warm up.
export { getEngineHost, getPresentation, setPresentation } from './engine';

export const engineWasmUrl: string | undefined = undefined;

export function prewarmEngine(): Promise<void> {
  return Promise.resolve();
}
