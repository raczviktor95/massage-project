import { DatePipe, DecimalPipe, NgFor, NgIf } from '@angular/common';
import { Component, OnInit, inject, ChangeDetectionStrategy } from '@angular/core';
import { RouterLink } from '@angular/router';
import { catchError, forkJoin, of } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { Article, MassageType, Masseur, MasseurReviewSummary } from '../../core/models/api.models';
import { AuthService } from '../../core/services/auth.service';
import { CatalogService } from '../../core/services/catalog.service';
import { MasseurReviewService } from '../../core/services/masseur-review.service';
import { formatPrice } from '../../shared/formatters';

@Component({
  selector: 'app-home',
  standalone: true,
  imports: [DatePipe, DecimalPipe, NgFor, NgIf, RouterLink, MatButtonModule, MatCardModule],
  templateUrl: './home.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './home.component.scss'
})
export class HomeComponent implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly catalog = inject(CatalogService);
  private readonly reviews = inject(MasseurReviewService);

  massageTypes: MassageType[] = [];
  masseurs: Masseur[] = [];
  articles: Article[] = [];
  reviewSummaryByMasseurId = new Map<string, MasseurReviewSummary>();
  error = '';
  readonly stars = [1, 2, 3, 4, 5];

  ngOnInit(): void {
    forkJoin({
      massageTypes: this.catalog.massageTypes$,
      masseurs: this.catalog.masseurs$,
      articles: this.catalog.articles$,
      reviews: this.reviews.summaries().pipe(catchError(() => of([])))
    }).subscribe({
      next: ({ massageTypes, masseurs, articles, reviews }) => {
        this.massageTypes = massageTypes;
        this.masseurs = masseurs;
        this.articles = articles;
        this.reviewSummaryByMasseurId = new Map(reviews.map((review) => [review.masseurId, review]));
      },
      error: (error) => this.error = error.message || 'Nem sikerült betölteni a főoldal adatait.'
    });
  }

  price(value: MassageType['price']): string {
    return formatPrice(value);
  }

  initials(masseur: Masseur): string {
    return `${masseur.firstName.charAt(0)}${masseur.lastName.charAt(0)}`;
  }

  reviewSummaryFor(masseur: Masseur): MasseurReviewSummary | undefined {
    return masseur.userId ? this.reviewSummaryByMasseurId.get(masseur.userId) : undefined;
  }

  roundedRating(summary: MasseurReviewSummary): number {
    return Math.round(summary.averageRating);
  }

  canBook(): boolean {
    const role = this.auth.session?.role;
    return !role || role === 'customer';
  }

  isLoggedIn(): boolean {
    return Boolean(this.auth.session);
  }
}
