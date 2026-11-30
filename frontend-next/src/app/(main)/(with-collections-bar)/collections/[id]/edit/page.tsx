"use client";

import { useEffect, useState } from "react";
import { useParams, useRouter } from "next/navigation";
import Link from "next/link";
import { ArrowLeft } from "lucide-react";
import { useAuth } from "@/contexts/AuthContext";
import { collectionsService } from "@/lib/services/collectionsService";
import {
  CollectionForm,
  type CollectionFormValues,
} from "@/components/collections/collection-form";
import { Button } from "@/components/ui/glass/button";
import { Skeleton } from "@/components/ui/glass/skeleton";

export default function EditCollectionPage() {
  const params = useParams();
  const router = useRouter();
  const { user } = useAuth();
  const id = params?.id as string | undefined;

  const [collection, setCollection] = useState<Awaited<
    ReturnType<typeof collectionsService.getCollectionById>
  > | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [isSubmitting, setIsSubmitting] = useState(false);

  useEffect(() => {
    if (!id) return;
    collectionsService
      .getCollectionById(id)
      .then(setCollection)
      .catch(() => setError("Failed to load collection"))
      .finally(() => setLoading(false));
  }, [id]);

  if (loading) {
    return (
      <div className="mx-auto max-w-2xl space-y-6 px-4 py-8 sm:px-6 lg:px-8">
        <Skeleton className="h-12 w-48" />
        <Skeleton className="h-10 w-full rounded-md" />
        <Skeleton className="h-10 w-full rounded-md" />
        <Skeleton className="h-32 w-full rounded-md" />
        <Skeleton className="h-10 w-28 rounded-md" />
      </div>
    );
  }

  if (error || !collection) {
    return (
      <div className="mx-auto max-w-2xl px-4 py-8 sm:px-6 lg:px-8">
        <div className="rounded-xl border border-red-500/30 bg-red-500/10 p-6 text-center">
          <p className="text-red-400">{error || "Collection not found"}</p>
          <Button
            variant="outline"
            className="mt-4"
            onClick={() => router.push("/collections/mine")}
          >
            Back to Collections
          </Button>
        </div>
      </div>
    );
  }

  if (collection.ownerId !== user?.id) {
    return (
      <div className="mx-auto max-w-2xl px-4 py-8 sm:px-6 lg:px-8">
        <div className="rounded-xl border border-red-500/30 bg-red-500/10 p-6 text-center">
          <p className="text-red-400">You don&apos;t have permission to edit this collection</p>
          <Button
            variant="outline"
            className="mt-4"
            onClick={() => router.push("/collections/mine")}
          >
            Back to Collections
          </Button>
        </div>
      </div>
    );
  }

  const handleSubmit = async (values: CollectionFormValues) => {
    setIsSubmitting(true);
    try {
      await collectionsService.updateCollection({
        id: collection.id,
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
          <Link href={`/collections/${id}`} aria-label="Back to this collection">
            <ArrowLeft />
          </Link>
        </Button>
        <div className="min-w-0">
          <p className="font-mono text-[11px] uppercase tracking-[0.16em] text-white/45">
            Collection
          </p>
          <h1 className="mt-1 text-balance text-3xl font-semibold tracking-tight text-white">
            Edit collection
          </h1>
          <p className="mt-1.5 max-w-md text-pretty text-sm text-white/60">
            Change the name, the mark, or who can open it.
          </p>
        </div>
      </div>
      <CollectionForm
        initialValues={{
          name: collection.name,
          description: collection.description ?? "",
          visibility: collection.visibility,
          password: "",
          avatar: collection.avatar,
        }}
        submitLabel="Save Changes"
        onSubmit={handleSubmit}
        isSubmitting={isSubmitting}
        onCancel={() => router.push(`/collections/${id}`)}
      />
    </div>
  );
}
