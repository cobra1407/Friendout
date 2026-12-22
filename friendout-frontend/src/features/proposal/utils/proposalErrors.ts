import axios from "axios";
import { getTranslation } from "@/i18n";

const KEY_PATTERN = /^(proposal|localisation)\.error_[a-z_]+$/;

/**
 * The API answers a failure with an i18n key as the body (e.g. "proposal.error_deadline_passed",
 * or "localisation.error_url_protocol" for unsafe links). This turns it into a message in the
 * user's language, and falls back to a generic one for anything else (network error, 500...).
 */
export const getProposalErrorMessage = (error: unknown): string => {
    if (axios.isAxiosError(error)) {
        const body: unknown = error.response?.data;
        // A text body is sometimes JSON-quoted; ValidationProblem bodies are objects and fall through.
        const key = typeof body === "string" ? body.replace(/^"|"$/g, "") : undefined;
        if (key && KEY_PATTERN.test(key)) return getTranslation(key);
    }

    return getTranslation("proposal.error_generic");
};
