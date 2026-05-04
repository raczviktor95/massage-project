import { NgIf } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { Masseur } from '../../../core/models/api.models';
import { CatalogService } from '../../../core/services/catalog.service';

@Component({
  selector: 'app-masseur-profile',
  standalone: true,
  imports: [NgIf, ReactiveFormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSnackBarModule],
  templateUrl: './masseur-profile.component.html',
  styleUrl: './masseur-profile.component.scss'
})
export class MasseurProfileComponent implements OnInit {
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly catalog = inject(CatalogService);
  private readonly snackBar = inject(MatSnackBar);

  masseur: Masseur | null = null;
  loading = false;

  readonly form = this.fb.group({
    description: ['', [Validators.maxLength(600)]]
  });

  ngOnInit(): void {
    this.catalog.getMyMasseurProfile().subscribe({
      next: (masseur) => {
        this.masseur = masseur;
        this.form.setValue({ description: masseur.description ?? '' });
      },
      error: (error: HttpErrorResponse) => this.snackBar.open(this.errorMessage(error, 'Nem sikerült betölteni a bemutatkozást.'), 'OK', { duration: 5000 })
    });
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.loading = true;
    this.catalog.updateMyMasseurDescription(this.form.getRawValue().description).subscribe({
      next: () => {
        this.loading = false;
        if (this.masseur) {
          this.masseur = { ...this.masseur, description: this.form.getRawValue().description };
        }
        this.snackBar.open('Bemutatkozás mentve.', 'OK', { duration: 2500 });
      },
      error: (error: HttpErrorResponse) => {
        this.loading = false;
        this.snackBar.open(this.errorMessage(error, 'Nem sikerült menteni a bemutatkozást.'), 'OK', { duration: 5000 });
      }
    });
  }

  private errorMessage(error: HttpErrorResponse, fallback: string): string {
    const backendMessage = error.error?.message;
    return backendMessage ? `${backendMessage} (${error.status})` : `${fallback} (${error.status})`;
  }
}
