// Pages a visitor can be sent back to after logging in: a shared activity or an activity page.
// Keep in sync with UrlSafety.IsSafeReturnPath on the backend, which is the real authority:
// this copy only avoids sending (or following) values the server would refuse anyway.
const SAFE_RETURN_PATH = /^\/(share|activities)\/[A-Za-z0-9_-]{1,100}$/;

export function isSafeReturnPath(path: string | null | undefined): path is string {
    return !!path && SAFE_RETURN_PATH.test(path);
}

/** Reads the `returnPath` query parameter, or null when it is missing or not allowed. */
export function getReturnPathFromSearch(search: string): string | null {
    const value = new URLSearchParams(search).get("returnPath");
    return isSafeReturnPath(value) ? value : null;
}

/** Builds the login page URL, remembering where the user wanted to go when the path is allowed. */
export function buildLoginUrl(returnPath?: string | null): string {
    return isSafeReturnPath(returnPath)
        ? `/login?returnPath=${encodeURIComponent(returnPath)}`
        : "/login";
}

/** Appends `returnPath` to an OAuth start URL (which may already carry a query string). */
export function withReturnPath(url: string, returnPath?: string | null): string {
    if (!isSafeReturnPath(returnPath)) return url;
    const separator = url.includes("?") ? "&" : "?";
    return `${url}${separator}returnPath=${encodeURIComponent(returnPath)}`;
}







