import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiService } from './api.service';
import { Appointment } from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class AppointmentService {
  private readonly api = inject(ApiService);

  list(): Observable<Appointment[]> {
    return this.api.get<Appointment[]>('/appointments');
  }

  create(masseurId: string, massageTypeId: string, startTime: string): Observable<Appointment> {
    return this.api.post<Appointment>('/appointments', {
      masseurId,
      massageTypeId,
      startTime
    });
  }

  confirm(id: string): Observable<void> {
    return this.api.post<void>(`/appointments/${id}/confirm`, {});
  }

  reject(id: string): Observable<void> {
    return this.api.post<void>(`/appointments/${id}/reject`, {});
  }

  move(id: string, startTime: string): Observable<void> {
    return this.api.post<void>(`/appointments/${id}/move`, { startTime });
  }
}
