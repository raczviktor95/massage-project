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

  create(startTime: string, endTime: string): Observable<Availability> {
    return this.api.post<Availability>('/availability', { startTime, endTime });
  }
}
