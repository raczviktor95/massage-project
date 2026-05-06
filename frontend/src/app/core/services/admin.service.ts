import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { AdminMasseurRequest, ApplicationSettings, Article, Masseur } from '../models/api.models';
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

  listArticles(): Observable<Article[]> {
    return this.api.get<Article[]>('/articles/admin');
  }

  createArticle(article: Omit<Article, 'id'>): Observable<Article> {
    return this.api.post<Article>('/articles', article);
  }

  updateArticle(id: string, article: Omit<Article, 'id'>): Observable<void> {
    return this.api.put<void>(`/articles/${id}`, article);
  }

  deleteArticle(id: string): Observable<void> {
    return this.api.delete<void>(`/articles/${id}`);
  }
}
