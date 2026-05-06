import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';
import { ApiService } from './api.service';
import { Appointment, ManualAppointmentRequest } from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class AppointmentService {
  private readonly api = inject(ApiService);

  list(): Observable<Appointment[]> {
    return this.api.get<Appointment[]>('/appointments').pipe(
      map((appointments) => appointments.filter((appointment) => this.isTodayOrFuture(appointment.startTime)))
    );
  }

  create(masseurId: string, massageTypeId: string, startTime: string): Observable<Appointment> {
    return this.api.post<Appointment>('/appointments', {
      masseurId,
      massageTypeId,
      startTime
    });
  }

  createManual(request: ManualAppointmentRequest): Observable<Appointment> {
    return this.api.post<Appointment>('/appointments/manual', request);
  }

  confirm(id: string): Observable<void> {
    return this.api.post<void>(`/appointments/${id}/confirm`, {});
  }

  reject(id: string): Observable<void> {
    return this.api.post<void>(`/appointments/${id}/reject`, {});
  }

  complete(id: string): Observable<void> {
    return this.api.post<void>(`/appointments/${id}/complete`, {});
  }

  markNoShow(id: string): Observable<void> {
    return this.api.post<void>(`/appointments/${id}/no-show`, {});
  }

  move(id: string, startTime: string): Observable<void> {
    return this.api.post<void>(`/appointments/${id}/move`, { startTime });
  }

  private isTodayOrFuture(startTime: string): boolean {
    const today = new Date();
    today.setHours(0, 0, 0, 0);
    return new Date(startTime).getTime() >= today.getTime();
  }
}
