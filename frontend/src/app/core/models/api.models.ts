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
  phone: string;
  password: string;
  confirmPassword: string;
  role: 'customer';
}

export interface MassageType {
  id: string;
  name: string;
  description?: string;
  imageUrl?: string;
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
  description?: string;
  imageUrl?: string;
  massageTypeIds?: string[];
  active: boolean;
}

export interface MasseurReview {
  id?: string;
  masseurId: string;
  customerName: string;
  rating: number;
  comment?: string;
  createdAt: string;
}

export interface MasseurReviewSummary {
  masseurId: string;
  averageRating: number;
  reviewCount: number;
  reviews: MasseurReview[];
}

export interface CreateMasseurReviewRequest {
  masseurId: string;
  rating: number;
  comment?: string;
}

export interface Customer {
  id?: string;
  userId?: string;
  firstName: string;
  lastName: string;
  email: string;
  phone: string;
  notes?: string;
}

export interface ApplicationSettings {
  id?: string;
  availabilityMinAdvanceHours: number;
  availabilityMaxAdvanceDays: number;
  availabilityCancellationDeadlineHours: number;
}

export interface AdminMasseurRequest {
  firstName: string;
  lastName: string;
  email: string;
  phone: string;
  description?: string;
  imageUrl?: string;
  password?: string;
  active: boolean;
}

export interface MasseurProfileRequest {
  description?: string;
  imageUrl?: string;
}

export interface Article {
  id: string;
  title: string;
  summary?: string;
  htmlContent: string;
  imageUrl?: string;
  active: boolean;
  publishedAtUtc: string;
}

export interface Availability {
  id?: string;
  masseurId: string;
  startTime: string;
  endTime: string;
  notes?: string;
}

export type AppointmentStatus = 'pending' | 'confirmed' | 'cancelled' | 'completed' | 'no_show';

export interface Appointment {
  id: string;
  customerId: string;
  guestName?: string;
  guestPhone?: string;
  masseurId: string;
  massageTypeId: string;
  startTime: string;
  endTime: string;
  status: AppointmentStatus;
  expiresAtUtc?: string;
  notes?: string;
  customerName?: string;
  customerEmail?: string;
  customerPhone?: string;
  customerNoShowCount?: number;
}

export interface ManualAppointmentRequest {
  customerUserId?: string;
  customerName?: string;
  customerPhone?: string;
  massageTypeId: string;
  startTime: string;
}

export interface BookingDraft {
  step: number;
  massageTypeId?: string;
  startTime?: string;
  masseurUserId?: string;
}
