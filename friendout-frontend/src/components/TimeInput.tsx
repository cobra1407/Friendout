import { useRef } from "react";
import { Clock } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";

interface TimeInputProps {
    id?: string;
    /** "HH:mm", or empty. */
    value: string;
    onChange: (nextValue: string) => void;
    ariaLabel: string;
    className?: string;
}

/** A time field that opens the picker when clicked anywhere after the digits, or on its clock. */
export function TimeInput({ id, value, onChange, ariaLabel, className }: TimeInputProps) {
    const inputRef = useRef<HTMLInputElement | null>(null);

    const openPicker = () => {
        inputRef.current?.focus();
        inputRef.current?.showPicker?.();
    };

    return (
        <div className={className}>
            <div className="relative">
                <Input
                    id={id}
                    type="time"
                    step={300}
                    value={value}
                    onChange={(e) => onChange(e.target.value)}
                    onMouseDown={(e) => {
                        const clickX = e.clientX - e.currentTarget.getBoundingClientRect().left;
                        // "HH:MM" takes about the first 70px: there, the digits stay editable by
                        // keyboard. Anywhere else opens the picker.
                        if (clickX > 70) {
                            e.preventDefault();
                            openPicker();
                        }
                    }}
                    className="pr-10 [&::-webkit-calendar-picker-indicator]:hidden [&::-webkit-calendar-picker-indicator]:appearance-none"
                    ref={inputRef}
                    aria-label={ariaLabel}
                />
                <Button
                    type="button"
                    variant="ghost"
                    size="icon"
                    className="absolute right-1 top-1/2 h-7 w-7 -translate-y-1/2 text-muted-foreground hover:text-foreground"
                    onClick={openPicker}
                    aria-label={ariaLabel}
                >
                    <Clock className="h-4 w-4" />
                </Button>
            </div>
        </div>
    );
}
