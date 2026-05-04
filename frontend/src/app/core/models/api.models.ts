export interface AuthResponse {
  token: string;
  expiresAtUtc: string;
  userId: string;
  email: string;
  role: UserRole;
}

export type UserRole = 'admin' | 'masseur' | 'customer';

export interface LoginRequest {
  email: string;
  password: string;
}

export interface RegisterRequest {
  username: string;
  email: string;
  password: string;
  confirmPassword: string;
  role: 'customer';
}

export interface MassageType {
  id: string;
  name: string;
  description?: string;
  durationMinutes: number;
  price: number | { $numberDecimal: string };
  active: boolean;
}

export interface Masseur {
  id?: string;
  userId?: string;
  firstName: string;
  lastName: string;
  email: string;
  phone: string;
  active: boolean;
}

export interface Availability {
  id?: string;
  masseurId: string;
  startTime: string;
  endTime: string;
  notes?: string;
}

export type AppointmentStatus = 'pending' | 'confirmed' | 'cancelled' | 'completed';

export interface Appointment {
  id: string;
  customerId: string;
  masseurId: string;
  massageTypeId: string;
  startTime: string;
  endTime: string;
  status: AppointmentStatus;
  expiresAtUtc?: string;
  notes?: string;
}

export interface BookingDraft {
  step: number;
  massageTypeId?: string;
  startTime?: string;
  masseurUserId?: string;
}
