import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { ClaimDetail } from '../core/models';
import {
  dateTime,
  money,
  shortDate,
  statusClass,
  statusLabel,
  typeLabel,
} from '../core/format';

@Component({
  selector: 'claim-detail-card',
  templateUrl: './claim-detail.html',
  styleUrl: './claim-detail.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ClaimDetailCard {
  readonly claim = input.required<ClaimDetail>();

  protected readonly money = money;
  protected readonly shortDate = shortDate;
  protected readonly dateTime = dateTime;
  protected readonly statusClass = statusClass;
  protected readonly statusLabel = statusLabel;
  protected readonly typeLabel = typeLabel;

  protected evidenceSize(bytes: number): string {
    return `${(bytes / (1024 * 1024)).toFixed(2)} MB`;
  }
}
