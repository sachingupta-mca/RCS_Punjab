export enum OtpChannel {
  Mobile = 0,
  Email = 1,
}

export interface SendOtpRequest {
  target: string;
  channel: OtpChannel;
}

export interface RegisterOtpRequest {
  name: string;
  mobileNumber?: string;
  email?: string;
  aadhaarNumber?: string;
  channel: OtpChannel;
  mobileOtp?: string;
  emailOtp?: string;
  district: string;
  tehsil: string;
  circle: string;
  password: string;
  confirmPassword: string;
}

export interface LoginOtpRequest {
  target: string;
  channel: OtpChannel;
  otp: string;
  password: string;
}

export interface ForgotPasswordOtpRequest {
  target: string;
  channel: OtpChannel;
  otp: string;
  password: string;
  confirmPassword: string;
}

export interface PasswordResetRequest {
  oldPassword: string;
  password: string;
  confirmPassword: string;
}

export interface AuthTokens {
  accessToken: string;
  refreshToken: string;
}

export interface MessageResponse {
  message: string;
  [key: string]: unknown;
}

export interface NumberResetRequest {
  target: string;
  channel: OtpChannel;
  otp: string;
  mobile: string;
}

export interface EmailResetRequest {
  target: string;
  channel: OtpChannel;
  otp: string;
  emailId: string;
}
