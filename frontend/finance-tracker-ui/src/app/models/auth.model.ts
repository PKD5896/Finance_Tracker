export interface RegisterRequest {
  name: string;
  email: string;
  username: string;
  password: string;
}
export interface LoginRequest {
  usernameOrEmail: string;
  password: string;
  force?: boolean;
}
export interface AuthResponse {
  accessToken: string;
  refreshToken: string;
  expiresAt: string;
  user: UserDto;
}
export interface UserDto {
  id: string;
  name: string;
  email: string;
  username?: string | null;
}
