import { getTranslation } from "@/i18n"

/**
 * Resolves a notification's title and message from its type and payload,
 * using the user's current locale via getTranslation.
 *
 * The payload is a dict of template variables (e.g. ActivityName, OrganizerName)
 * that map to {{placeholders}} in the i18n strings.
 */
export function formatNotification(
    type: string,
    payload: Record<string, string>
): { title: string; message: string } {
    const knownTypes = [
        "ActivityModified",
        "ActivityCanceled",
        "ActivityReminder",
        "InvitationReceived",
        "AccessRequestApproved",
        "AccessRequestDenied",
        "AccessRequestReceived",
        "AccountDeleted",
        "ProposalConfirmed",
        "ProposalModified",
    ]

    const key = knownTypes.includes(type) ? type : "default"

    // Notifications saved before "what changed" existed have no Changes value.
    const params = { Changes: "", ...payload }

    const title   = getTranslation(`notifications.types.${key}.title`,   params)
    const message = getTranslation(`notifications.types.${key}.message`, params).trim()

    return { title, message }
}
