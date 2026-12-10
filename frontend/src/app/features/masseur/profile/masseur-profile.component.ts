import { NgIf } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, ChangeDetectionStrategy } from '@angular/core';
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
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './masseur-profile.component.scss'
})
export class MasseurProfileComponent implements OnInit {
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly catalog = inject(CatalogService);
  private readonly snackBar = inject(MatSnackBar);

  masseur: Masseur | null = null;
  loading = false;

  readonly form = this.fb.group({
    description: ['', [Validators.maxLength(600)]],
    imageUrl: ['']
  });

  ngOnInit(): void {
    this.catalog.getMyMasseurProfile().subscribe({
      next: (masseur) => {
        this.masseur = masseur;
        this.form.setValue({
          description: masseur.description ?? '',
          imageUrl: masseur.imageUrl ?? ''
        });
      },
      error: (error: HttpErrorResponse) => this.snackBar.open(this.errorMessage(error, 'Nem sikerült betölteni a profilt.'), 'OK', { duration: 5000 })
    });
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    this.loading = true;
    this.catalog.updateMyMasseurProfile({
      description: value.description.trim() || undefined,
      imageUrl: value.imageUrl.trim() || undefined
    }).subscribe({
      next: () => {
        this.loading = false;
        if (this.masseur) {
          this.masseur = {
            ...this.masseur,
            description: value.description,
            imageUrl: value.imageUrl
          };
        }
        this.snackBar.open('Profil mentve.', 'OK', { duration: 2500 });
      },
      error: (error: HttpErrorResponse) => {
        this.loading = false;
        this.snackBar.open(this.errorMessage(error, 'Nem sikerült menteni a profilt.'), 'OK', { duration: 5000 });
      }
    });
  }

  onImageSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) {
      return;
    }

    if (!file.type.startsWith('image/')) {
      this.snackBar.open('Csak képfájlt lehet feltölteni.', 'OK', { duration: 3000 });
      input.value = '';
      return;
    }

    if (file.size > 5_000_000) {
      this.snackBar.open('A kép legfeljebb 5 MB lehet.', 'OK', { duration: 4000 });
      input.value = '';
      return;
    }

    const reader = new FileReader();
    reader.onload = () => this.form.controls.imageUrl.setValue(String(reader.result || ''));
    reader.readAsDataURL(file);
  }

  removeImage(): void {
    this.form.controls.imageUrl.setValue('');
  }

  initials(): string {
    if (!this.masseur) {
      return '';
    }

    return `${this.masseur.firstName.charAt(0)}${this.masseur.lastName.charAt(0)}`;
  }

  private errorMessage(error: HttpErrorResponse, fallback: string): string {
    const backendMessage = error.error?.message;
    return backendMessage ? `${backendMessage} (${error.status})` : `${fallback} (${error.status})`;
  }
}
