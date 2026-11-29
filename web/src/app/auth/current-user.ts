/** What `GET /api/me` answers. */
export type CurrentUser = { id: string; login: string; name: string | null; avatarUrl: string };
