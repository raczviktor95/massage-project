import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiService } from './api.service';
import { CreateMasseurReviewRequest, MasseurReview, MasseurReviewSummary } from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class MasseurReviewService {
  private readonly api = inject(ApiService);

  summaries(): Observable<MasseurReviewSummary[]> {
    return this.api.get<MasseurReviewSummary[]>('/masseur-reviews');
  }

  mine(): Observable<MasseurReview[]> {
    return this.api.get<MasseurReview[]>('/masseur-reviews/mine');
  }

  save(request: CreateMasseurReviewRequest): Observable<MasseurReview> {
    return this.api.post<MasseurReview>('/masseur-reviews', request);
  }
}
