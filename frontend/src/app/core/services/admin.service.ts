import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { AdminMasseurRequest, ApplicationSettings, Masseur } from '../models/api.models';
import { ApiService } from './api.service';

@Injectable({ providedIn: 'root' })
export class AdminService {
  private readonly api = inject(ApiService);

  getSettings(): Observable<ApplicationSettings> {
    return this.api.get<ApplicationSettings>('/admin/settings');
  }

  updateSettings(settings: ApplicationSettings): Observable<ApplicationSettings> {
    return this.api.put<ApplicationSettings>('/admin/settings', settings);
  }

  listMasseurs(): Observable<Masseur[]> {
    return this.api.get<Masseur[]>('/masseurs');
  }

  createMasseur(request: AdminMasseurRequest): Observable<Masseur> {
    return this.api.post<Masseur>('/masseurs/admin', request);
  }

  updateMasseur(id: string, request: AdminMasseurRequest): Observable<void> {
    return this.api.put<void>(`/masseurs/admin/${id}`, request);
  }

  deleteMasseur(id: string): Observable<void> {
    return this.api.delete<void>(`/masseurs/admin/${id}`);
  }
}
