"use client";

import { useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import Link from "next/link";
import { ArrowLeft } from "lucide-react";
import { collectionsService } from "@/lib/services/collectionsService";
import { getCollectionDefaults } from "@/lib/services/contentDefaultsService";
import { CollectionForm } from "@/components/collections/collection-form";
import { Button } from "@/components/ui/glass/button";

export default function CreateCollectionPage() {
  const router = useRouter();
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [initialValues, setInitialValues] = useState<{
    visibility?: "Public" | "Private" | "Unlisted";
  }>({});

  useEffect(() => {
    const defaults = getCollectionDefaults();
    setInitialValues({ visibility: defaults.visibility });
  }, []);

  const handleSubmit = async (values: {
    name: string;
    description: string;
    visibility: "Public" | "Private" | "Unlisted";
    password?: string;
    avatar?: string;
  }) => {
    setIsSubmitting(true);
    try {
      const collection = await collectionsService.createCollection({
        name: values.name,
        description: values.description || undefined,
        visibility: values.visibility,
        password: values.password,
        avatar: values.avatar,
      });
      router.push(`/collections/${collection.id}`);
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <div className="mx-auto max-w-2xl px-4 py-8 sm:px-6 lg:px-8">
      <div className="mb-8 flex items-center gap-3">
        <Button variant="glass" size="icon-sm" asChild className="shrink-0">
          <Link href="/collections/mine" aria-label="Back to your collections">
            <ArrowLeft />
          </Link>
        </Button>
        <div className="min-w-0">
          <p className="font-mono text-[11px] uppercase tracking-[0.16em] text-white/45">
            Collection
          </p>
          <h1 className="mt-1 text-balance text-3xl font-semibold tracking-tight text-white">
            New collection
          </h1>
          <p className="mt-1.5 max-w-md text-pretty text-sm text-white/60">
            Keep a set of models under one name.
          </p>
        </div>
      </div>
      <CollectionForm
        initialValues={initialValues}
        submitLabel="Create collection"
        onSubmit={handleSubmit}
        isSubmitting={isSubmitting}
        onCancel={() => router.push("/collections/mine")}
      />
    </div>
  );
}
