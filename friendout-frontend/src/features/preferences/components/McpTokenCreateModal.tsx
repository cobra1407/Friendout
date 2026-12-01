import { useState } from "react"
import axios from "axios"
import { Check, ChevronDown, Copy, Eye, EyeOff } from "lucide-react"
import { toast } from "sonner"
import { Button } from "@/components/ui/button"
import { Checkbox } from "@/components/ui/checkbox"
import { FieldError } from "@/components/ui/FieldError"
import { Input } from "@/components/ui/input"
import { Modal, ModalDescription, ModalHeader, ModalTitle } from "@/components/ui/modal"
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover"
import { getTranslation } from "@/i18n"
import {
    MCP_SCOPES,
    type CreatedMcpToken,
    type CreateMcpTokenPayload,
    type McpScope,
} from "@/features/preferences/types/mcpToken.type"

const LIFETIMES = [30, 90, 365]
const DEFAULT_LIFETIME = 90
const KNOWN_ERRORS = ["invalid_name", "token_limit_reached", "user_not_allowed"]

// The MCP endpoint lives on the same host as the API, outside of /api.
const MCP_URL = `${new URL(import.meta.env.VITE_API_BASE_URL ?? "/api", window.location.origin).origin}/mcp`

interface McpTokenCreateModalProps {
    isCreating: boolean
    onCreate: (payload: CreateMcpTokenPayload) => Promise<CreatedMcpToken>
    onClose: () => void
}

/** Mounted only while open, so its state (including the raw token) disappears on close. */
export function McpTokenCreateModal({ isCreating, onCreate, onClose }: McpTokenCreateModalProps) {
    const [name, setName] = useState("")
    // Least privilege by default: write access is opt-in.
    const [scopes, setScopes] = useState<McpScope[]>(["ReadActivities"])
    const [lifetimeDays, setLifetimeDays] = useState(DEFAULT_LIFETIME)
    const [rawToken, setRawToken] = useState<string | undefined>()
    const [error, setError] = useState<string | undefined>()
    const [isTokenRevealed, setIsTokenRevealed] = useState(false)
    const [isLifetimeOpen, setIsLifetimeOpen] = useState(false)

    const revealToken = () => setIsTokenRevealed(true)
    const hideToken = () => setIsTokenRevealed(false)

    const toggleScope = (scope: McpScope, checked: boolean) =>
        setScopes((current) => (checked ? [...current, scope] : current.filter((s) => s !== scope)))

    const handleCreate = async () => {
        setError(undefined)

        try {
            const created = await onCreate({ name: name.trim(), scopes, lifetimeDays })
            setRawToken(created.rawToken)
        } catch (err) {
            const code: unknown = axios.isAxiosError(err) ? err.response?.data?.error : undefined
            const key = typeof code === "string" && KNOWN_ERRORS.includes(code) ? code : "generic"
            setError(getTranslation(`preferences.mcp_tokens.error_${key}`))
        }
    }

    const copy = async (value: string) => {
        try {
            await navigator.clipboard.writeText(value)
            toast.success(getTranslation("preferences.mcp_tokens.copied"))
        } catch {
            // The clipboard API is unavailable over plain HTTP outside localhost.
            toast.error(getTranslation("preferences.mcp_tokens.copy_error"))
        }
    }

    const copyableField = (label: string, value: string, secret = false) => (
        <div className="space-y-1">
            <p className="text-sm font-medium">{label}</p>
            <div className="flex gap-2">
                <Input
                    readOnly
                    value={value}
                    aria-label={label}
                    // A password-type input keeps the secret masked until the eye button is held down.
                    type={secret && !isTokenRevealed ? "password" : "text"}
                    autoComplete="off"
                    onFocus={(e) => e.target.select()}
                />
                {secret && (
                    <Button
                        type="button"
                        variant="outline"
                        size="icon"
                        className="touch-none select-none"
                        aria-label={getTranslation("preferences.mcp_tokens.reveal_hold")}
                        title={getTranslation("preferences.mcp_tokens.reveal_hold")}
                        onPointerDown={revealToken}
                        onPointerUp={hideToken}
                        onPointerLeave={hideToken}
                        onPointerCancel={hideToken}
                        // Prevents the long-press context menu on touch devices.
                        onContextMenu={(e) => e.preventDefault()}
                        onKeyDown={(e) => {
                            if (e.key === " " || e.key === "Enter") revealToken()
                        }}
                        onKeyUp={hideToken}
                        onBlur={hideToken}
                    >
                        {isTokenRevealed ? <EyeOff /> : <Eye />}
                    </Button>
                )}
                <Button
                    variant="outline"
                    size="icon"
                    onClick={() => copy(value)}
                    aria-label={getTranslation("preferences.mcp_tokens.copy")}
                >
                    <Copy />
                </Button>
            </div>
        </div>
    )

    if (rawToken) {
        return (
            // No close button, overlay click or Escape: the token could not be displayed again, so the only way out is the button.
            <Modal open onClose={onClose} displayCloseButton={false} className="max-w-md">
                <ModalHeader>
                    <ModalTitle>{getTranslation("preferences.mcp_tokens.created_title")}</ModalTitle>
                    <ModalDescription>{getTranslation("preferences.mcp_tokens.created_description")}</ModalDescription>
                </ModalHeader>
                {copyableField(getTranslation("preferences.mcp_tokens.token_label"), rawToken, true)}
                {copyableField(getTranslation("preferences.mcp_tokens.url_label"), MCP_URL)}
                <div className="flex justify-end">
                    <Button onClick={onClose}>{getTranslation("preferences.mcp_tokens.done")}</Button>
                </div>
            </Modal>
        )
    }

    return (
        <Modal open onClose={onClose} displayCloseButton={!isCreating} className="max-w-md">
            <ModalHeader>
                <ModalTitle>{getTranslation("preferences.mcp_tokens.create_title")}</ModalTitle>
                <ModalDescription>{getTranslation("preferences.mcp_tokens.create_description")}</ModalDescription>
            </ModalHeader>

            <div className="space-y-1">
                <label htmlFor="mcp-token-name" className="text-sm font-medium">
                    {getTranslation("preferences.mcp_tokens.name_label")}
                </label>
                <Input
                    id="mcp-token-name"
                    value={name}
                    maxLength={100}
                    placeholder={getTranslation("preferences.mcp_tokens.name_placeholder")}
                    onChange={(e) => setName(e.target.value)}
                    disabled={isCreating}
                />
            </div>

            <fieldset className="space-y-2">
                <legend className="text-sm font-medium mb-2">
                    {getTranslation("preferences.mcp_tokens.scopes_label")}
                </legend>
                {MCP_SCOPES.map((scope) => (
                    <div key={scope} className="flex items-center gap-2">
                        <Checkbox
                            id={`mcp-scope-${scope}`}
                            checked={scopes.includes(scope)}
                            onCheckedChange={(checked) => toggleScope(scope, checked === true)}
                            disabled={isCreating}
                        />
                        <label htmlFor={`mcp-scope-${scope}`} className="text-sm cursor-pointer">
                            {getTranslation(`preferences.mcp_tokens.scopes.${scope}`)}
                        </label>
                    </div>
                ))}
            </fieldset>

            <div className="space-y-1">
                <p className="text-sm font-medium">{getTranslation("preferences.mcp_tokens.lifetime_label")}</p>
                <Popover open={isLifetimeOpen} onOpenChange={setIsLifetimeOpen}>
                    <PopoverTrigger asChild>
                        <Button
                            type="button"
                            variant="outline"
                            role="combobox"
                            aria-expanded={isLifetimeOpen}
                            aria-label={getTranslation("preferences.mcp_tokens.lifetime_label")}
                            className="h-10 w-full justify-between font-normal"
                            disabled={isCreating}
                        >
                            {getTranslation("preferences.mcp_tokens.lifetime_days", { days: lifetimeDays })}
                            <ChevronDown className="opacity-50" />
                        </Button>
                    </PopoverTrigger>
                    <PopoverContent align="start" className="w-(--radix-popover-trigger-width) p-1">
                        {LIFETIMES.map((days) => (
                            <button
                                key={days}
                                type="button"
                                className="flex w-full cursor-pointer items-center gap-2 rounded-sm px-2 py-1.5 text-sm outline-none hover:bg-accent hover:text-accent-foreground focus-visible:bg-accent"
                                onClick={() => {
                                    setLifetimeDays(days)
                                    setIsLifetimeOpen(false)
                                }}
                            >
                                <span className="flex size-4 items-center justify-center">
                                    {days === lifetimeDays && <Check className="size-4" />}
                                </span>
                                {getTranslation("preferences.mcp_tokens.lifetime_days", { days })}
                            </button>
                        ))}
                    </PopoverContent>
                </Popover>
            </div>

            <FieldError message={error} />

            <div className="flex justify-end gap-2">
                <Button variant="outline" onClick={onClose} disabled={isCreating}>
                    {getTranslation("common.cancel")}
                </Button>
                <Button onClick={handleCreate} disabled={!name.trim() || scopes.length === 0 || isCreating}>
                    {getTranslation("preferences.mcp_tokens.create_button")}
                </Button>
            </div>
        </Modal>
    )
}
