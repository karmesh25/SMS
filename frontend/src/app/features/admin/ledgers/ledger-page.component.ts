import { Component, effect, inject, OnInit } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatIconModule } from '@angular/material/icon';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatDialog } from '@angular/material/dialog';
import { PageHeaderComponent } from '../../../shared/components/page-header/page-header.component';
import { MasterDataService } from '../../../core/services/master-data.service';
import { SiteContextService } from '../../../core/services/site-context.service';
import { ToastService } from '../../../core/services/toast.service';
import { NameEditDialogComponent } from '../../../shared/components/master-edit/name-edit-dialog.component';
import { ConfirmDialogComponent } from '../../../shared/components/confirm-dialog/confirm-dialog.component';

interface MainLedger { id: string; ledgerName: string; description?: string; }
interface SubLedger {
  id: string;
  ledgerName: string;
  flatNo?: string;
  mainLedgerId: string;
  mainLedgerName?: string;
}
interface Sub2Ledger {
  id: string;
  ledgerName: string;
  subLedgerId: string;
  subLedgerName?: string;
  mainLedgerId?: string;
  mainLedgerName?: string;
}

type LedgerPanel = 'main' | 'sub' | 'sub2';

@Component({
  selector: 'app-ledger-page',
  standalone: true,
  imports: [
    ReactiveFormsModule, MatTableModule, MatButtonModule, MatButtonToggleModule,
    MatFormFieldModule, MatInputModule, MatSelectModule, MatIconModule, MatPaginatorModule, PageHeaderComponent
  ],
  template: `
    <app-page-header title="Ledger Management" subtitle="Main, sub, and sub-2 ledgers"></app-page-header>

    <mat-button-toggle-group
      class="ledger-tabs"
      [value]="activePanel"
      (change)="onPanelChange($event.value)">
      <mat-button-toggle value="main">Main Ledger</mat-button-toggle>
      <mat-button-toggle value="sub">Sub Ledger</mat-button-toggle>
      <mat-button-toggle value="sub2">Sub-2 Ledger</mat-button-toggle>
    </mat-button-toggle-group>

    @if (activePanel === 'main') {
      <section class="panel">
        <form [formGroup]="mainForm" class="compact-bar" (ngSubmit)="addMain()">
          <mat-form-field appearance="outline" subscriptSizing="dynamic" class="name-field">
            <mat-label>Name</mat-label>
            <input matInput formControlName="ledgerName" />
          </mat-form-field>
          <button mat-flat-button color="primary" type="submit" [disabled]="mainForm.invalid">+ Add</button>
        </form>

        <div class="abr-scroll-x">
          <table mat-table [dataSource]="mainLedgers" class="mat-elevation-z1">
            <ng-container matColumnDef="ledgerName"><th mat-header-cell *matHeaderCellDef>Name</th><td mat-cell *matCellDef="let row">{{ row.ledgerName }}</td></ng-container>
            <ng-container matColumnDef="actions"><th mat-header-cell *matHeaderCellDef>Actions</th>
              <td mat-cell *matCellDef="let row">
                <button mat-button (click)="editMain(row); $event.stopPropagation()">Edit</button>
                <button mat-button color="warn" (click)="deleteMain(row); $event.stopPropagation()">Delete</button>
              </td>
            </ng-container>
            <tr mat-header-row *matHeaderRowDef="mainCols"></tr>
            <tr mat-row *matRowDef="let row; columns: mainCols" [class.selected]="row.id === filterMainId" (click)="openSubPanel(row)"></tr>
          </table>
        </div>
      </section>
    } @else if (activePanel === 'sub') {
      <section class="panel">
        <div class="compact-bar">
          <mat-form-field appearance="outline" subscriptSizing="dynamic" class="picker-field">
            <mat-label>Main Ledger</mat-label>
            <mat-select [value]="filterMainId" (selectionChange)="onSubMainFilter($event.value)">
              <mat-option value="">All</mat-option>
              @for (main of mainLedgers; track main.id) {
                <mat-option [value]="main.id">{{ main.ledgerName }}</mat-option>
              }
            </mat-select>
          </mat-form-field>

          <ng-container [formGroup]="subForm">
            <mat-form-field appearance="outline" subscriptSizing="dynamic" class="name-field">
              <mat-label>Sub Name</mat-label>
              <input matInput formControlName="ledgerName" (keyup.enter)="addSub()" />
            </mat-form-field>
            <button mat-flat-button color="primary" type="button" (click)="addSub()" [disabled]="!filterMainId || subForm.invalid">+ Add Sub</button>
          </ng-container>

          <ng-container [formGroup]="searchForm">
            <mat-form-field appearance="outline" subscriptSizing="dynamic" class="search-field">
              <mat-label>Search by Flat</mat-label>
              <input matInput formControlName="searchFlat" (keyup.enter)="search()" />
              <button matSuffix mat-icon-button type="button" (click)="search()" aria-label="Search">
                <mat-icon>search</mat-icon>
              </button>
            </mat-form-field>
          </ng-container>
        </div>

        <div class="abr-scroll-x">
          <table mat-table [dataSource]="subLedgers" class="mat-elevation-z1">
            <ng-container matColumnDef="mainLedgerName"><th mat-header-cell *matHeaderCellDef>Main Ledger</th><td mat-cell *matCellDef="let row">{{ row.mainLedgerName || '-' }}</td></ng-container>
            <ng-container matColumnDef="ledgerName"><th mat-header-cell *matHeaderCellDef>Name</th><td mat-cell *matCellDef="let row">{{ row.ledgerName }}</td></ng-container>
            <ng-container matColumnDef="flatNo"><th mat-header-cell *matHeaderCellDef>Flat</th><td mat-cell *matCellDef="let row">{{ row.flatNo || '-' }}</td></ng-container>
            <ng-container matColumnDef="actions"><th mat-header-cell *matHeaderCellDef>Actions</th>
              <td mat-cell *matCellDef="let row">
                <button mat-button (click)="openSub2Panel(row); $event.stopPropagation()">Sub-2</button>
                <button mat-button (click)="editSub(row)">Edit</button>
                <button mat-button color="warn" (click)="deleteSub(row)">Delete</button>
              </td>
            </ng-container>
            <tr mat-header-row *matHeaderRowDef="subCols"></tr>
            <tr mat-row *matRowDef="let row; columns: subCols" [class.selected]="row.id === filterSubId" (click)="selectSubForFilter(row)"></tr>
          </table>
        </div>
        <mat-paginator
          [length]="subTotal"
          [pageSize]="subPageSize"
          [pageIndex]="subPage - 1"
          [pageSizeOptions]="[25, 50, 100]"
          (page)="onSubPage($event)" />
      </section>
    } @else {
      <section class="panel">
        <div class="compact-bar">
          <mat-form-field appearance="outline" subscriptSizing="dynamic" class="picker-field">
            <mat-label>Main Ledger</mat-label>
            <mat-select [value]="filterMainId" (selectionChange)="onSub2MainFilter($event.value)">
              <mat-option value="">All</mat-option>
              @for (main of mainLedgers; track main.id) {
                <mat-option [value]="main.id">{{ main.ledgerName }}</mat-option>
              }
            </mat-select>
          </mat-form-field>
          <mat-form-field appearance="outline" subscriptSizing="dynamic" class="picker-field">
            <mat-label>Sub Ledger</mat-label>
            <mat-select [value]="filterSubId" (selectionChange)="onSub2SubFilter($event.value)">
              <mat-option value="">All</mat-option>
              @for (sub of filterSubOptions; track sub.id) {
                <mat-option [value]="sub.id">{{ sub.ledgerName }}</mat-option>
              }
            </mat-select>
          </mat-form-field>

          <ng-container [formGroup]="sub2Form">
            <mat-form-field appearance="outline" subscriptSizing="dynamic" class="name-field">
              <mat-label>Sub-2 Name</mat-label>
              <input matInput formControlName="ledgerName" (keyup.enter)="addSub2()" />
            </mat-form-field>
            <button mat-flat-button color="primary" type="button" (click)="addSub2()" [disabled]="!filterMainId || !filterSubId || sub2Form.invalid">+ Add Sub-2</button>
          </ng-container>
        </div>

        <div class="abr-scroll-x">
          <table mat-table [dataSource]="sub2Ledgers" class="mat-elevation-z1">
            <ng-container matColumnDef="mainLedgerName"><th mat-header-cell *matHeaderCellDef>Main Ledger</th><td mat-cell *matCellDef="let row">{{ row.mainLedgerName || '-' }}</td></ng-container>
            <ng-container matColumnDef="subLedgerName"><th mat-header-cell *matHeaderCellDef>Sub</th><td mat-cell *matCellDef="let row">{{ row.subLedgerName || '-' }}</td></ng-container>
            <ng-container matColumnDef="ledgerName"><th mat-header-cell *matHeaderCellDef>Name</th><td mat-cell *matCellDef="let row">{{ row.ledgerName }}</td></ng-container>
            <ng-container matColumnDef="actions"><th mat-header-cell *matHeaderCellDef>Actions</th>
              <td mat-cell *matCellDef="let row">
                <button mat-button (click)="editSub2(row)">Edit</button>
                <button mat-button color="warn" (click)="deleteSub2(row)">Delete</button>
              </td>
            </ng-container>
            <tr mat-header-row *matHeaderRowDef="sub2Cols"></tr>
            <tr mat-row *matRowDef="let row; columns: sub2Cols"></tr>
          </table>
        </div>
        <mat-paginator
          [length]="sub2Total"
          [pageSize]="sub2PageSize"
          [pageIndex]="sub2Page - 1"
          [pageSizeOptions]="[25, 50, 100]"
          (page)="onSub2Page($event)" />
      </section>
    }
  `,
  styles: [`
    .ledger-tabs {
      display: flex;
      width: 100%;
      margin-bottom: 0.75rem;
    }
    .ledger-tabs mat-button-toggle {
      flex: 1;
      height: 36px;
      line-height: 36px;
    }
    .panel { margin-top: 0.5rem; }
    .compact-bar {
      display: flex;
      gap: 0.75rem;
      align-items: flex-start;
      flex-wrap: wrap;
      margin-bottom: 0.75rem;
    }
    .picker-field { width: 180px; flex-shrink: 0; }
    .name-field { flex: 1; min-width: 160px; }
    .search-field { width: 200px; flex-shrink: 0; }
    table { width: 100%; min-width: 480px; }
    tr.selected { background: var(--abr-info-soft); }
    .empty-hint { color: var(--abr-text-muted); padding: 1rem 0; }

    @media (max-width: 599px) {
      .picker-field,
      .search-field,
      .name-field { width: 100%; }
    }
  `]
})
export class LedgerPageComponent implements OnInit {
  private readonly masterData = inject(MasterDataService);
  private readonly siteContext = inject(SiteContextService);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(FormBuilder);
  private readonly dialog = inject(MatDialog);

  mainLedgers: MainLedger[] = [];
  subLedgers: SubLedger[] = [];
  sub2Ledgers: Sub2Ledger[] = [];
  filterSubOptions: SubLedger[] = [];
  mainCols = ['ledgerName', 'actions'];
  subCols = ['mainLedgerName', 'ledgerName', 'flatNo', 'actions'];
  sub2Cols = ['mainLedgerName', 'subLedgerName', 'ledgerName', 'actions'];

  filterMainId = '';
  filterSubId = '';
  siteId: string | null = null;
  activePanel: LedgerPanel = 'main';

  subPage = 1;
  subPageSize = 25;
  subTotal = 0;
  sub2Page = 1;
  sub2PageSize = 25;
  sub2Total = 0;

  mainForm = this.fb.nonNullable.group({ ledgerName: ['', Validators.required] });
  subForm = this.fb.nonNullable.group({ ledgerName: ['', Validators.required], flatNo: [''] });
  sub2Form = this.fb.nonNullable.group({ ledgerName: ['', Validators.required] });
  searchForm = this.fb.nonNullable.group({ searchFlat: [''] });

  constructor() {
    effect(() => {
      this.siteId = this.siteContext.activeSiteId();
      if (this.siteId) this.loadMain();
    });
  }

  ngOnInit(): void {
    this.siteContext.loadSites().subscribe();
    this.siteId = this.siteContext.activeSiteId();
    if (this.siteId) this.loadMain();
  }

  onPanelChange(panel: LedgerPanel): void {
    this.activePanel = panel;
    if (panel === 'sub') this.loadSubList();
    if (panel === 'sub2') {
      this.loadFilterSubOptions();
      this.loadSub2List();
    }
  }

  loadMain(): void {
    if (!this.siteId) return;
    this.masterData.getMainLedgers(this.siteId).subscribe({
      next: (r) => {
        if (!r.success) return;
        this.mainLedgers = r.data as MainLedger[];
        if (this.activePanel === 'sub') this.loadSubList();
        if (this.activePanel === 'sub2') {
          this.loadFilterSubOptions();
          this.loadSub2List();
        }
      }
    });
  }

  loadSubList(): void {
    if (!this.siteId) return;
    const params: { siteId: string; mainLedgerId?: string; page: number; pageSize: number } = {
      siteId: this.siteId,
      page: this.subPage,
      pageSize: this.subPageSize
    };
    if (this.filterMainId) params.mainLedgerId = this.filterMainId;
    this.masterData.getSubLedgersBySite(params).subscribe({
      next: (r) => {
        if (!r.success || !r.data) return;
        const data = r.data as { items: SubLedger[]; totalCount: number };
        this.subLedgers = data.items ?? [];
        this.subTotal = data.totalCount ?? 0;
      }
    });
  }

  loadSub2List(): void {
    if (!this.siteId) return;
    const params: {
      siteId: string;
      mainLedgerId?: string;
      subLedgerId?: string;
      page: number;
      pageSize: number;
    } = {
      siteId: this.siteId,
      page: this.sub2Page,
      pageSize: this.sub2PageSize
    };
    if (this.filterMainId) params.mainLedgerId = this.filterMainId;
    if (this.filterSubId) params.subLedgerId = this.filterSubId;
    this.masterData.getSub2LedgersBySite(params).subscribe({
      next: (r) => {
        if (!r.success || !r.data) return;
        const data = r.data as { items: Sub2Ledger[]; totalCount: number };
        this.sub2Ledgers = data.items ?? [];
        this.sub2Total = data.totalCount ?? 0;
      }
    });
  }

  loadFilterSubOptions(): void {
    if (!this.filterMainId) {
      this.filterSubOptions = [];
      return;
    }
    this.masterData.getSubLedgers(this.filterMainId).subscribe({
      next: (r) => {
        if (!r.success) return;
        this.filterSubOptions = r.data as SubLedger[];
        if (this.filterSubId && !this.filterSubOptions.some((s) => s.id === this.filterSubId)) {
          this.filterSubId = '';
        }
      }
    });
  }

  onSubMainFilter(mainId: string): void {
    this.filterMainId = mainId ?? '';
    this.subPage = 1;
    this.loadSubList();
  }

  onSub2MainFilter(mainId: string): void {
    this.filterMainId = mainId ?? '';
    this.filterSubId = '';
    this.sub2Page = 1;
    this.loadFilterSubOptions();
    this.loadSub2List();
  }

  onSub2SubFilter(subId: string): void {
    this.filterSubId = subId ?? '';
    this.sub2Page = 1;
    this.loadSub2List();
  }

  selectSubForFilter(row: SubLedger): void {
    this.filterMainId = row.mainLedgerId;
    this.filterSubId = row.id;
  }

  onSubPage(e: PageEvent): void {
    this.subPage = e.pageIndex + 1;
    this.subPageSize = e.pageSize;
    this.loadSubList();
  }

  onSub2Page(e: PageEvent): void {
    this.sub2Page = e.pageIndex + 1;
    this.sub2PageSize = e.pageSize;
    this.loadSub2List();
  }

  addMain(): void {
    if (!this.siteId) return;
    this.masterData.createMainLedger({ ...this.mainForm.getRawValue(), siteId: this.siteId }).subscribe({
      next: (r) => { if (r.success) { this.toast.success('Main ledger added'); this.mainForm.reset(); this.loadMain(); } }
    });
  }

  openSubPanel(row: MainLedger): void {
    this.filterMainId = row.id;
    this.subPage = 1;
    this.activePanel = 'sub';
    this.loadSubList();
  }

  openSub2Panel(row: SubLedger): void {
    this.filterMainId = row.mainLedgerId;
    this.filterSubId = row.id;
    this.sub2Page = 1;
    this.activePanel = 'sub2';
    this.loadFilterSubOptions();
    this.loadSub2List();
  }

  editMain(row: MainLedger): void {
    const ref = this.dialog.open(NameEditDialogComponent, {
      data: { title: 'Edit Main Ledger', label: 'Ledger Name', value: row.ledgerName }
    });
    ref.afterClosed().subscribe((result) => {
      if (!result || !this.siteId) return;
      this.masterData.updateMainLedger(row.id, { ledgerName: result.value, siteId: this.siteId }).subscribe({
        next: (r) => { if (r.success) { this.toast.success('Main ledger updated'); this.loadMain(); } }
      });
    });
  }

  deleteMain(row: MainLedger): void {
    const ref = this.dialog.open(ConfirmDialogComponent, {
      data: { title: 'Delete Main Ledger', message: `Delete "${row.ledgerName}"?` }
    });
    ref.afterClosed().subscribe((confirmed) => {
      if (!confirmed) return;
      this.masterData.deleteMainLedger(row.id).subscribe({
        next: (r) => {
          if (r.success) {
            this.toast.success('Main ledger deleted');
            if (this.filterMainId === row.id) {
              this.filterMainId = '';
              this.filterSubId = '';
            }
            this.loadMain();
          }
        }
      });
    });
  }

  addSub(): void {
    if (!this.filterMainId) return;
    this.masterData.createSubLedger({ mainLedgerId: this.filterMainId, ledgerName: this.subForm.value.ledgerName! }).subscribe({
      next: (r) => {
        if (r.success) {
          this.toast.success('Sub ledger added');
          this.subForm.reset();
          this.loadSubList();
        }
      }
    });
  }

  editSub(row: SubLedger): void {
    const ref = this.dialog.open(NameEditDialogComponent, {
      data: { title: 'Edit Sub Ledger', label: 'Ledger Name', value: row.ledgerName }
    });
    ref.afterClosed().subscribe((result) => {
      if (!result) return;
      this.masterData.updateSubLedger(row.id, { ledgerName: result.value, mainLedgerId: row.mainLedgerId }).subscribe({
        next: (r) => { if (r.success) { this.toast.success('Sub ledger updated'); this.loadSubList(); } }
      });
    });
  }

  deleteSub(row: SubLedger): void {
    const ref = this.dialog.open(ConfirmDialogComponent, {
      data: { title: 'Delete Sub Ledger', message: `Delete "${row.ledgerName}"?` }
    });
    ref.afterClosed().subscribe((confirmed) => {
      if (!confirmed) return;
      this.masterData.deleteSubLedger(row.id).subscribe({
        next: (r) => {
          if (r.success) {
            this.toast.success('Sub ledger deleted');
            if (this.filterSubId === row.id) this.filterSubId = '';
            this.loadSubList();
          }
        }
      });
    });
  }

  addSub2(): void {
    if (!this.filterSubId) return;
    this.masterData.createSub2Ledger({ subLedgerId: this.filterSubId, ledgerName: this.sub2Form.value.ledgerName! }).subscribe({
      next: (r) => {
        if (r.success) {
          this.toast.success('Sub-2 ledger added');
          this.sub2Form.reset();
          this.loadSub2List();
        }
      }
    });
  }

  editSub2(row: Sub2Ledger): void {
    const ref = this.dialog.open(NameEditDialogComponent, {
      data: { title: 'Edit Sub-2 Ledger', label: 'Ledger Name', value: row.ledgerName }
    });
    ref.afterClosed().subscribe((result) => {
      if (!result) return;
      this.masterData.updateSub2Ledger(row.id, { ledgerName: result.value, subLedgerId: row.subLedgerId }).subscribe({
        next: (r) => { if (r.success) { this.toast.success('Sub-2 ledger updated'); this.loadSub2List(); } }
      });
    });
  }

  deleteSub2(row: Sub2Ledger): void {
    const ref = this.dialog.open(ConfirmDialogComponent, {
      data: { title: 'Delete Sub-2 Ledger', message: `Delete "${row.ledgerName}"?` }
    });
    ref.afterClosed().subscribe((confirmed) => {
      if (!confirmed) return;
      this.masterData.deleteSub2Ledger(row.id).subscribe({
        next: (r) => {
          if (r.success) {
            this.toast.success('Sub-2 ledger deleted');
            this.loadSub2List();
          }
        }
      });
    });
  }

  search(): void {
    const flatNo = this.searchForm.value.searchFlat;
    if (!this.siteId || !flatNo) {
      this.subPage = 1;
      this.loadSubList();
      return;
    }
    this.masterData.searchSubLedgers(this.siteId, flatNo).subscribe({
      next: (r) => {
        if (!r.success) return;
        this.subLedgers = r.data as SubLedger[];
        this.subTotal = this.subLedgers.length;
        this.subPage = 1;
      }
    });
  }
}
