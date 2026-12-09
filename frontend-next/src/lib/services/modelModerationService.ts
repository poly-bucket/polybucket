import axiosInstance from "@/lib/api/axiosConfig";

export interface ModelModerationQueueItem {
  id: string;
  name: string;
  description: string;
  thumbnailUrl?: string;
  userName: string;
  fileFormat: string;
  createdAt: string;
  status: number;
}

export interface ModelsAwaitingModerationResponse {
  items: ModelModerationQueueItem[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export async function getModelsAwaitingModeration(
  page = 1,
  pageSize = 20
): Promise<ModelsAwaitingModerationResponse> {
  const { data } = await axiosInstance.get<ModelsAwaitingModerationResponse>(
    "/api/moderation/models",
    { params: { page, pageSize } }
  );
  return data;
}

export async function approveModel(modelId: string): Promise<void> {
  await axiosInstance.post(`/api/moderation/models/${modelId}/approve`);
}

export async function rejectModel(modelId: string, reason?: string): Promise<void> {
  await axiosInstance.post(`/api/moderation/models/${modelId}/reject`, { reason });
}

export interface ModelModerationStatus {
  status?: "Pending" | "Approved" | "Rejected" | null;
  submittedAt?: string | null;
  reviewedAt?: string | null;
  reviewedByUsername?: string | null;
}

export async function getModelModerationStatus(
  modelId: string
): Promise<ModelModerationStatus> {
  const { data } = await axiosInstance.get<ModelModerationStatus>(
    `/api/models/${modelId}/moderation-status`
  );
  return data;
}

export interface ApprovedModelItem {
  id: string;
  name: string;
  thumbnailUrl?: string | null;
  fileFormat?: string | null;
  authorUsername: string;
  createdAt?: string | null;
  reviewedAt?: string | null;
  reviewedByUsername: string;
}

export interface ApprovedModelsResponse {
  items: ApprovedModelItem[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export async function getApprovedModels(
  page = 1,
  pageSize = 20
): Promise<ApprovedModelsResponse> {
  const { data } = await axiosInstance.get<ApprovedModelsResponse>(
    "/api/moderation/models/approved",
    { params: { page, pageSize } }
  );
  return data;
}

export interface RejectedModelItem {
  id: string;
  name: string;
  thumbnailUrl?: string | null;
  fileFormat?: string | null;
  authorUsername: string;
  createdAt?: string | null;
  reviewedAt?: string | null;
  reviewedByUsername: string;
  rejectionReason?: string | null;
}

export interface RejectedModelsResponse {
  items: RejectedModelItem[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export async function getRejectedModels(
  page = 1,
  pageSize = 20
): Promise<RejectedModelsResponse> {
  const { data } = await axiosInstance.get<RejectedModelsResponse>(
    "/api/moderation/models/rejected",
    { params: { page, pageSize } }
  );
  return data;
}
