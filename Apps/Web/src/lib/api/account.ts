export interface UserResponse {
  id: string;
  name: string | null;
  firstSurname: string | null;
  secondSurname: string | null;
  fullName: string | null;
  email: string;
  phoneNumber: string | null;
  profilePhotoUrl: string | null;
  /** Zona del navegador, como America/Mexico_City; es null si todavía no se guarda. */
  timeZone: string | null;
  createdAt: string;
  updatedAt: string;
}

/** Los campos ausentes no cambian; los opcionales se borran con null. */
export interface UpdateProfileRequest {
  name?: string;
  firstSurname?: string;
  secondSurname?: string | null;
  email?: string;
  phoneNumber?: string | null;
}

export interface ChangePasswordRequest {
  currentPassword: string;
  newPassword: string;
}

/** Valores del formulario de perfil; un campo opcional vacío es "". */
export type ProfileValues = Record<keyof UpdateProfileRequest, string>;

export function toProfileValues(user: UserResponse): ProfileValues {
  return {
    name: user.name ?? "",
    firstSurname: user.firstSurname ?? "",
    secondSurname: user.secondSurname ?? "",
    email: user.email,
    phoneNumber: user.phoneNumber ?? "",
  };
}

/** Límites de la API; el teléfono admite además separadores, que la API descarta. */
export const PROFILE_MAX_LENGTHS: Record<keyof ProfileValues, number> = {
  name: 60,
  firstSurname: 40,
  secondSurname: 40,
  email: 254,
  phoneNumber: 32,
};

export const PHOTO_TYPES = ["image/jpeg", "image/png", "image/webp"];
export const PHOTO_MAX_BYTES = 5 * 1024 * 1024;

/** Explica por qué no se puede subir el archivo, o devuelve null si se puede. */
export function getPhotoError(file: File): string | null {
  if (!PHOTO_TYPES.includes(file.type)) return "La foto debe ser una imagen JPEG, PNG o WebP.";
  if (file.size === 0) return "El archivo está vacío.";
  if (file.size > PHOTO_MAX_BYTES) return "La foto no puede superar los 5 MB.";
  return null;
}

export const PASSWORD_MAX_LENGTH = 128;

/** Las mismas reglas que la API. */
export const passwordRules: { label: string; test: (password: string) => boolean }[] = [
  { label: "Al menos 8 caracteres", test: (password) => password.length >= 8 },
  { label: "Una letra mayúscula", test: (password) => /\p{Lu}/u.test(password) },
  { label: "Una letra minúscula", test: (password) => /\p{Ll}/u.test(password) },
  { label: "Un número", test: (password) => /\p{Nd}/u.test(password) },
  { label: "Un símbolo", test: (password) => /[^\p{Lu}\p{Ll}\p{Nd}\s]/u.test(password) },
];
