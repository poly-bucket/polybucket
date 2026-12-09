"use client";

import { useLayoutEffect, useRef, useState } from "react";
import { ChevronDown, ChevronUp } from "lucide-react";
import { Button } from "@/components/primitives/button";
import { cn } from "@/lib/utils";

const EMPTY_DESCRIPTION = "No description provided.";

interface ModelDetailsDescriptionProps {
  description: string | null | undefined;
}

export function ModelDetailsDescription({
  description,
}: ModelDetailsDescriptionProps) {
  const text = description?.trim() || EMPTY_DESCRIPTION;
  const isPlaceholder = text === EMPTY_DESCRIPTION;
  const contentRef = useRef<HTMLParagraphElement>(null);
  const [expanded, setExpanded] = useState(false);
  const [overflows, setOverflows] = useState(false);

  useLayoutEffect(() => {
    const el = contentRef.current;
    if (!el || expanded || isPlaceholder) {
      return;
    }
    const measure = () => {
      setOverflows(el.scrollHeight > el.clientHeight + 1);
    };
    measure();
    window.addEventListener("resize", measure);
    return () => window.removeEventListener("resize", measure);
  }, [text, expanded, isPlaceholder]);

  const showToggle = !isPlaceholder && (overflows || expanded);

  const isCollapsedWithOverflow = !expanded && overflows;

  return (
    <div>
      <div className="relative">
        <p
          ref={contentRef}
          className={cn(
            "whitespace-pre-wrap text-white/80 leading-relaxed",
            !expanded && !isPlaceholder && "line-clamp-[12]"
          )}
        >
          {text}
        </p>
        {isCollapsedWithOverflow && (
          <div
            className="pointer-events-none absolute inset-x-0 bottom-0 h-16 bg-gradient-to-t from-[#120a1f]/95 via-[#120a1f]/50 to-transparent"
            aria-hidden
          />
        )}
      </div>
      {showToggle && (
        <Button
          type="button"
          variant="glass"
          size="sm"
          className="mt-3 w-full border-white/25 text-white hover:border-white/40"
          onClick={() => setExpanded((value) => !value)}
          aria-expanded={expanded}
        >
          {expanded ? (
            <>
              Show less
              <ChevronUp className="size-4" />
            </>
          ) : (
            <>
              Read full description
              <ChevronDown className="size-4" />
            </>
          )}
        </Button>
      )}
    </div>
  );
}