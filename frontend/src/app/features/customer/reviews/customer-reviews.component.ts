import { DatePipe, NgFor, NgIf } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, ChangeDetectionStrategy } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { forkJoin } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { Masseur, MasseurReview } from '../../../core/models/api.models';
import { CatalogService } from '../../../core/services/catalog.service';
import { MasseurReviewService } from '../../../core/services/masseur-review.service';

@Component({
  selector: 'app-customer-reviews',
  standalone: true,
  imports: [
    DatePipe,
    NgFor,
    NgIf,
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatSnackBarModule
  ],
  templateUrl: './customer-reviews.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './customer-reviews.component.scss'
})
export class CustomerReviewsComponent implements OnInit {
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly catalog = inject(CatalogService);
  private readonly reviews = inject(MasseurReviewService);
  private readonly snackBar = inject(MatSnackBar);

  masseurs: Masseur[] = [];
  myReviews: MasseurReview[] = [];
  loading = false;
  readonly stars = [1, 2, 3, 4, 5];

  readonly form = this.fb.group({
    masseurId: ['', Validators.required],
    rating: [5, [Validators.required, Validators.min(1), Validators.max(5)]],
    comment: ['']
  });

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    forkJoin({
      masseurs: this.catalog.masseurs$,
      reviews: this.reviews.mine()
    }).subscribe({
      next: ({ masseurs, reviews }) => {
        this.masseurs = masseurs;
        this.myReviews = reviews;
        this.form.controls.masseurId.setValue(this.masseurs[0]?.userId ?? '');
        this.applyExistingReview();
      },
      error: () => this.snackBar.open('Nem sikerült betölteni az értékelési adatokat.', 'OK', { duration: 4000 })
    });
  }

  onMasseurChanged(): void {
    this.applyExistingReview();
  }

  setRating(rating: number): void {
    this.form.controls.rating.setValue(rating);
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    this.loading = true;
    this.reviews.save({
      masseurId: value.masseurId,
      rating: value.rating,
      comment: value.comment.trim() || undefined
    }).subscribe({
      next: (review) => {
        this.loading = false;
        this.myReviews = [
          review,
          ...this.myReviews.filter((item) => item.masseurId !== review.masseurId)
        ];
        this.snackBar.open('Értékelés mentve.', 'OK', { duration: 2500 });
      },
      error: (error: HttpErrorResponse) => {
        this.loading = false;
        this.snackBar.open(error.error?.message || 'Nem sikerült menteni az értékelést.', 'OK', { duration: 4000 });
      }
    });
  }

  masseurName(id: string): string {
    const masseur = this.masseurs.find((item) => item.userId === id || item.id === id);
    return masseur ? `${masseur.firstName} ${masseur.lastName}` : 'Masszőr';
  }

  private applyExistingReview(): void {
    const selectedMasseurId = this.form.controls.masseurId.value;
    const existing = this.myReviews.find((review) => review.masseurId === selectedMasseurId);
    this.form.controls.rating.setValue(existing?.rating ?? 5);
    this.form.controls.comment.setValue(existing?.comment ?? '');
  }
}
