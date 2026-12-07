import { apiFetch } from "./helper";

// ============================================
// Tipos / DTOs
// ============================================

export interface MentionSuggestionResponse {
  userId: string;
  fullName: string | null;
  email: string;
  profilePhotoUrl: string | null;
  mentionHandle: string;
}

export interface UserMentionResponse {
  id: string;
  taskId: string;
  teamId: string | null;
  mentionedUserId: string;
  mentionedUserName: string | null;
  mentionedByUserId: string;
  mentionedByName: string | null;
  createdAt: string;
}

// ============================================
// Servicio de Mentions
// ============================================

export const mentionsApi = {
  /** GET /api/teams/{teamId}/mentions/search?query= */
  search(teamId: string, query = ""): Promise<MentionSuggestionResponse[]> {
    const params = new URLSearchParams();
    if (query) params.set("query", query);
    const value = params.toString();
    return apiFetch<MentionSuggestionResponse[]>(
      `/teams/${encodeURIComponent(teamId)}/mentions/search${value ? `?${value}` : ""}`,
      { method: "GET" },
    );
  },

  /** GET /api/tasks/{taskId}/mentions */
  getForTask(taskId: string): Promise<UserMentionResponse[]> {
    return apiFetch<UserMentionResponse[]>(`/tasks/${encodeURIComponent(taskId)}/mentions`, {
      method: "GET",
    });
  },
};
