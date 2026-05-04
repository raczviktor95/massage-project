import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiService } from './api.service';
import { Availability } from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class AvailabilityService {
  private readonly api = inject(ApiService);

  list(): Observable<Availability[]> {
    return this.api.get<Availability[]>('/availability');
  }

  listMine(): Observable<Availability[]> {
    return this.api.get<Availability[]>('/availability/mine');
  }

  create(startTime: string, endTime: string): Observable<Availability> {
    return this.api.post<Availability>('/availability', { startTime, endTime });
  }

  update(id: string, startTime: string, endTime: string): Observable<void> {
    return this.api.put<void>(`/availability/${id}`, { startTime, endTime });
  }

  delete(id: string): Observable<void> {
    return this.api.delete<void>(`/availability/${id}`);
  }
}
