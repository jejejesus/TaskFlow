"use server";

import { revalidatePath } from "next/cache";
import { ApiError } from "@/lib/api/helper";
import { serverApiFetch } from "@/lib/api/server";
import {
  ProjectStatus,
  type CreateProjectComponentRequest,
  type CreateProjectVersionRequest,
  type ProjectComponentResponse,
  type ProjectResponse,
  type ProjectSettingsResponse,
  type ProjectVersionResponse,
  type UpdateProjectSettingsRequest,
} from "@/lib/api/projects";

export type ProjectActionResult<T> =
  | { success: true; data: T }
  | { success: false; error: string; status?: number };

const guidPattern = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

function errorResult(cause: unknown): ProjectActionResult<never> {
  if (cause instanceof ApiError)
    return { success: false, error: cause.message, status: cause.status };
  return { success: false, error: "No se pudo completar la operación." };
}

function revalidateProjects() {
  try {
    revalidatePath("/", "page");
    revalidatePath("/projects", "page");
    revalidatePath("/projects/[projectSlug]", "page");
    revalidatePath("/projects/[projectSlug]/settings", "page");
    revalidatePath("/teams", "page");
    revalidatePath("/teams/[teamSlug]", "page");
  } catch (error) {
    console.error("Unable to revalidate project data", error);
  }
}

function isValidOptionalGuid(value: string | null | undefined) {
  return value == null || (typeof value === "string" && guidPattern.test(value));
}

function normalizeReleaseDate(value: string | null | undefined): string | null {
  if (value == null || !value.trim()) return null;
  const date = new Date(value);
  return Number.isFinite(date.getTime()) ? date.toISOString() : null;
}

function isValidReleaseDate(value: string | null | undefined) {
  return value == null || !value.trim() || Number.isFinite(new Date(value).getTime());
}

export async function changeProjectStatusAction(
  projectId: string,
  status: ProjectStatus,
): Promise<ProjectActionResult<ProjectResponse>> {
  if (
    typeof projectId !== "string" ||
    !guidPattern.test(projectId) ||
    ![ProjectStatus.Active, ProjectStatus.Archived, ProjectStatus.Closed].includes(status)
  ) {
    return { success: false, error: "El estado del proyecto no es válido." };
  }

  try {
    const data = await serverApiFetch<ProjectResponse>(`/projects/${projectId}/status`, {
      method: "PATCH",
      body: JSON.stringify({ status }),
    });
    revalidateProjects();
    return { success: true, data };
  } catch (cause) {
    return errorResult(cause);
  }
}

export async function assignProjectLeadAction(
  projectId: string,
  leadUserId: string,
): Promise<ProjectActionResult<ProjectResponse>> {
  if (
    typeof projectId !== "string" ||
    !guidPattern.test(projectId) ||
    typeof leadUserId !== "string" ||
    !guidPattern.test(leadUserId)
  ) {
    return { success: false, error: "El responsable del proyecto no es válido." };
  }

  try {
    const data = await serverApiFetch<ProjectResponse>(`/projects/${projectId}/lead`, {
      method: "PUT",
      body: JSON.stringify({ leadUserId }),
    });
    revalidateProjects();
    return { success: true, data };
  } catch (cause) {
    return errorResult(cause);
  }
}

export async function updateProjectSettingsAction(
  projectId: string,
  input: UpdateProjectSettingsRequest,
): Promise<ProjectActionResult<ProjectSettingsResponse>> {
  if (
    typeof projectId !== "string" ||
    !guidPattern.test(projectId) ||
    !input ||
    typeof input.enableBoard !== "boolean" ||
    typeof input.enableSprints !== "boolean" ||
    typeof input.enableComponents !== "boolean" ||
    typeof input.enableVersions !== "boolean"
  ) {
    return { success: false, error: "La configuración del proyecto no es válida." };
  }

  try {
    const data = await serverApiFetch<ProjectSettingsResponse>(`/projects/${projectId}/settings`, {
      method: "PUT",
      body: JSON.stringify({
        enableBoard: input.enableBoard,
        enableSprints: input.enableSprints,
        enableComponents: input.enableComponents,
        enableVersions: input.enableVersions,
      }),
    });
    revalidateProjects();
    return { success: true, data };
  } catch (cause) {
    return errorResult(cause);
  }
}

export async function saveComponentAction(
  projectId: string,
  componentId: string | null,
  input: CreateProjectComponentRequest,
): Promise<ProjectActionResult<ProjectComponentResponse>> {
  if (
    typeof projectId !== "string" ||
    !guidPattern.test(projectId) ||
    (componentId !== null && (typeof componentId !== "string" || !guidPattern.test(componentId))) ||
    !input ||
    typeof input.name !== "string" ||
    !input.name.trim() ||
    input.name.trim().length > 80 ||
    (input.description != null &&
      (typeof input.description !== "string" || input.description.length > 500)) ||
    !isValidOptionalGuid(input.leadUserId)
  ) {
    return { success: false, error: "Los datos del componente no son válidos." };
  }

  try {
    const body = JSON.stringify({
      name: input.name.trim(),
      description: input.description,
      leadUserId: input.leadUserId ?? null,
    });
    const data = await serverApiFetch<ProjectComponentResponse>(
      componentId
        ? `/projects/${projectId}/components/${componentId}`
        : `/projects/${projectId}/components`,
      {
        method: componentId ? "PUT" : "POST",
        body,
      },
    );
    revalidateProjects();
    return { success: true, data };
  } catch (cause) {
    return errorResult(cause);
  }
}

export async function deleteComponentAction(
  projectId: string,
  componentId: string,
): Promise<ProjectActionResult<null>> {
  if (
    typeof projectId !== "string" ||
    !guidPattern.test(projectId) ||
    typeof componentId !== "string" ||
    !guidPattern.test(componentId)
  ) {
    return { success: false, error: "El identificador del componente no es válido." };
  }

  try {
    await serverApiFetch<void>(`/projects/${projectId}/components/${componentId}`, {
      method: "DELETE",
    });
    revalidateProjects();
    return { success: true, data: null };
  } catch (cause) {
    return errorResult(cause);
  }
}

export async function saveVersionAction(
  projectId: string,
  versionId: string | null,
  input: CreateProjectVersionRequest,
): Promise<ProjectActionResult<ProjectVersionResponse>> {
  if (
    typeof projectId !== "string" ||
    !guidPattern.test(projectId) ||
    (versionId !== null && (typeof versionId !== "string" || !guidPattern.test(versionId))) ||
    !input ||
    typeof input.name !== "string" ||
    !input.name.trim() ||
    input.name.trim().length > 60 ||
    (input.description != null &&
      (typeof input.description !== "string" || input.description.length > 500)) ||
    !isValidReleaseDate(input.releaseDate)
  ) {
    return { success: false, error: "Los datos de la versión no son válidos." };
  }

  try {
    const body = JSON.stringify({
      name: input.name.trim(),
      description: input.description,
      releaseDate: normalizeReleaseDate(input.releaseDate),
    });
    const data = await serverApiFetch<ProjectVersionResponse>(
      versionId
        ? `/projects/${projectId}/versions/${versionId}`
        : `/projects/${projectId}/versions`,
      {
        method: versionId ? "PUT" : "POST",
        body,
      },
    );
    revalidateProjects();
    return { success: true, data };
  } catch (cause) {
    return errorResult(cause);
  }
}

export async function deleteVersionAction(
  projectId: string,
  versionId: string,
): Promise<ProjectActionResult<null>> {
  if (
    typeof projectId !== "string" ||
    !guidPattern.test(projectId) ||
    typeof versionId !== "string" ||
    !guidPattern.test(versionId)
  ) {
    return { success: false, error: "El identificador de la versión no es válido." };
  }

  try {
    await serverApiFetch<void>(`/projects/${projectId}/versions/${versionId}`, {
      method: "DELETE",
    });
    revalidateProjects();
    return { success: true, data: null };
  } catch (cause) {
    return errorResult(cause);
  }
}

export async function releaseVersionAction(
  projectId: string,
  versionId: string,
  releaseDate?: string | null,
): Promise<ProjectActionResult<ProjectVersionResponse>> {
  if (
    typeof projectId !== "string" ||
    !guidPattern.test(projectId) ||
    typeof versionId !== "string" ||
    !guidPattern.test(versionId) ||
    !isValidReleaseDate(releaseDate)
  ) {
    return { success: false, error: "Los datos de la publicación no son válidos." };
  }

  try {
    const data = await serverApiFetch<ProjectVersionResponse>(
      `/projects/${projectId}/versions/${versionId}/release`,
      {
        method: "POST",
        body: JSON.stringify({ releaseDate: normalizeReleaseDate(releaseDate) }),
      },
    );
    revalidateProjects();
    return { success: true, data };
  } catch (cause) {
    return errorResult(cause);
  }
}

export async function archiveVersionAction(
  projectId: string,
  versionId: string,
): Promise<ProjectActionResult<ProjectVersionResponse>> {
  if (
    typeof projectId !== "string" ||
    !guidPattern.test(projectId) ||
    typeof versionId !== "string" ||
    !guidPattern.test(versionId)
  ) {
    return { success: false, error: "El identificador de la versión no es válido." };
  }

  try {
    const data = await serverApiFetch<ProjectVersionResponse>(
      `/projects/${projectId}/versions/${versionId}/archive`,
      { method: "POST" },
    );
    revalidateProjects();
    return { success: true, data };
  } catch (cause) {
    return errorResult(cause);
  }
}
