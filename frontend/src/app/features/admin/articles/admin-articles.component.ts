import { DatePipe, NgFor, NgIf } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, ChangeDetectionStrategy } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Observable } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { Article } from '../../../core/models/api.models';
import { AdminService } from '../../../core/services/admin.service';

type ArticlePayload = Omit<Article, 'id'>;

@Component({
  selector: 'app-admin-articles',
  standalone: true,
  imports: [
    DatePipe,
    NgFor,
    NgIf,
    ReactiveFormsModule,
    MatButtonModule,
    MatCardModule,
    MatCheckboxModule,
    MatFormFieldModule,
    MatInputModule,
    MatSnackBarModule
  ],
  templateUrl: './admin-articles.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './admin-articles.component.scss'
})
export class AdminArticlesComponent implements OnInit {
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly admin = inject(AdminService);
  private readonly snackBar = inject(MatSnackBar);

  articles: Article[] = [];
  editingArticle: Article | null = null;
  loading = false;

  readonly form = this.fb.group({
    title: ['', [Validators.required, Validators.maxLength(120)]],
    summary: ['', [Validators.maxLength(220)]],
    htmlContent: ['', Validators.required],
    imageUrl: [''],
    active: [true],
    publishedAtUtc: [this.localDateTimeValue(new Date()), Validators.required]
  });

  ngOnInit(): void {
    this.load();
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.loading = true;
    const payload = this.formPayload();
    const request: Observable<Article | void> = this.editingArticle
      ? this.admin.updateArticle(this.editingArticle.id, payload)
      : this.admin.createArticle(payload);

    request.subscribe({
      next: () => {
        this.snackBar.open(this.editingArticle ? 'Cikk módosítva.' : 'Cikk létrehozva.', 'OK', { duration: 2500 });
        this.resetForm();
        this.load();
      },
      error: (error: HttpErrorResponse) => {
        this.loading = false;
        this.snackBar.open(error.error?.message || 'Nem sikerült menteni a cikket.', 'OK', { duration: 4000 });
      }
    });
  }

  edit(article: Article): void {
    this.editingArticle = article;
    this.form.setValue({
      title: article.title,
      summary: article.summary ?? '',
      htmlContent: article.htmlContent,
      imageUrl: article.imageUrl ?? '',
      active: article.active,
      publishedAtUtc: this.localDateTimeValue(new Date(article.publishedAtUtc))
    });
  }

  delete(article: Article): void {
    if (!window.confirm(`Biztosan törlöd ezt a cikket: ${article.title}?`)) {
      return;
    }

    this.loading = true;
    this.admin.deleteArticle(article.id).subscribe({
      next: () => {
        this.snackBar.open('Cikk törölve.', 'OK', { duration: 2500 });
        if (this.editingArticle?.id === article.id) {
          this.resetForm();
        }
        this.load();
      },
      error: (error: HttpErrorResponse) => {
        this.loading = false;
        this.snackBar.open(error.error?.message || 'Nem sikerült törölni a cikket.', 'OK', { duration: 4000 });
      }
    });
  }

  resetForm(): void {
    this.editingArticle = null;
    this.form.reset({
      title: '',
      summary: '',
      htmlContent: '',
      imageUrl: '',
      active: true,
      publishedAtUtc: this.localDateTimeValue(new Date())
    });
  }

  insertHtml(snippet: string): void {
    const current = this.form.controls.htmlContent.value;
    this.form.controls.htmlContent.setValue(`${current}${current ? '\n' : ''}${snippet}`);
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

  private load(): void {
    this.loading = true;
    this.admin.listArticles().subscribe({
      next: (items) => {
        this.articles = items;
        this.loading = false;
      },
      error: (error: HttpErrorResponse) => {
        this.loading = false;
        this.snackBar.open(error.error?.message || 'Nem sikerült betölteni a cikkeket.', 'OK', { duration: 4000 });
      }
    });
  }

  private formPayload(): ArticlePayload {
    const value = this.form.getRawValue();
    return {
      title: value.title.trim(),
      summary: value.summary.trim() || undefined,
      htmlContent: value.htmlContent.trim(),
      imageUrl: value.imageUrl.trim() || undefined,
      active: value.active,
      publishedAtUtc: new Date(value.publishedAtUtc).toISOString()
    };
  }

  private localDateTimeValue(date: Date): string {
    const year = date.getFullYear();
    const month = `${date.getMonth() + 1}`.padStart(2, '0');
    const day = `${date.getDate()}`.padStart(2, '0');
    const hour = `${date.getHours()}`.padStart(2, '0');
    const minute = `${date.getMinutes()}`.padStart(2, '0');
    return `${year}-${month}-${day}T${hour}:${minute}`;
  }
}
