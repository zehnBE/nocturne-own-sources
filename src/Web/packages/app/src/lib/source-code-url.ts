import { PUBLIC_SOURCE_CODE_URL } from "$app/env/public";

const UPSTREAM = "https://github.com/nightscout/nocturne";

/**
 * Where the source of the running build is published: upstream, unless the operator of a modified build names its
 * own place with PUBLIC_SOURCE_CODE_URL (AGPL-3.0 section 13).
 */
export const sourceCodeUrl: string = PUBLIC_SOURCE_CODE_URL || UPSTREAM;

/**
 * The page of one commit of the running build. A modified build's commits are not upstream's, so its link goes to
 * the published source itself.
 */
export function sourceCommitUrl(commit: string): string {
  return PUBLIC_SOURCE_CODE_URL ? sourceCodeUrl : `${UPSTREAM}/commit/${commit}`;
}
