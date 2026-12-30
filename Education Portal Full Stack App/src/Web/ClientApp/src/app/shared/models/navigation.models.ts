export type NavBadgeVariant = 'primary' | 'secondary' | 'success' | 'warning' | 'error' | 'outlined';

export type AppIconName =
  | 'layout-grid'
  | 'git-branch'
  | 'bar-chart-3'
  | 'monitor'
  | 'home'
  | 'message-circle'
  | 'calendar'
  | 'mail'
  | 'kanban'
  | 'user-circle'
  | 'shopping-cart'
  | 'phone'
  | 'book-open'
  | 'refresh-cw'
  | 'users'
  | 'file-text'
  | 'ticket'
  | 'receipt'
  | 'check-square'
  | 'newspaper'
  | 'shield-check'
  | 'git-fork'
  | 'dollar-sign'
  | 'settings'
  | 'help-circle'
  | 'layers'
  | 'blocks'
  | 'form-input'
  | 'table'
  | 'pie-chart'
  | 'lock'
  | 'user-plus'
  | 'key-round'
  | 'plug'
  | 'plug-zap'
  | 'bot'
  | 'alert-triangle'
  | 'wrench'
  | 'trending-up'
  | 'piggy-bank'
  | 'wallet'
  | 'banknote'
  | 'flag'
  | 'clock'
  | 'mouse-pointer-click'
  | 'send'
  | 'play'
  | 'rocket'
  | 'credit-card'
  | 'arrow-up-right'
  | 'arrow-down-right'
  | 'globe'
  | 'bell'
  | 'inbox'
  | 'search'
  | 'sun'
  | 'moon'
  | 'menu'
  | 'more-vertical'
  | 'plus'
  | 'trash-2'
  | 'edit-3'
  | 'eye'
  | 'eye-off'
  | 'map-pin'
  | 'bed-double'
  | 'check'
  | 'x'
  | 'chevron-down'
  | 'chevron-left'
  | 'chevron-right'
  | 'sliders-horizontal'
  | 'info'
  | 'users-round'
  | 'log-out' | 'alarm-clock' | 'archive' | 'award' | 'book-marked' | 'box' | 'briefcase' | 'building' | 'building-2' | 'bus' | 'calculator' | 'calendar-check' | 'calendar-days' | 'chart-bar' | 'chart-line' | 'clipboard-check' | 'clipboard-list' | 'coins' | 'contact' | 'database' | 'door-closed' | 'door-open' | 'file-check' | 'file-clock' | 'file-stack' | 'file-spreadsheet' | 'fingerprint' | 'graduation-cap' | 'hand-coins' | 'handshake' | 'heart-pulse' | 'history' | 'file-search' | 'hourglass' | 'house' | 'id-card' | 'image' | 'landmark' | 'layers-2' | 'library' | 'library-big' | 'list-checks' | 'map' | 'message-square' | 'notebook' | 'notebook-pen' | 'package' | 'palette' | 'pen-line' | 'percent' | 'presentation' | 'qr-code' | 'receipt-text' | 'repeat' | 'school' | 'settings-2' | 'shield' | 'shield-user' | 'sparkles' | 'star' | 'sunrise' | 'tag' | 'trophy' | 'umbrella' | 'upload' | 'user-check' | 'user-cog' | 'user-round' | 'user-round-plus' | 'arrow-up-from-line' | 'book-copy' | 'calendar-clock' | 'calendar-off' | 'calendar-sync' | 'list-ordered' | 'list-tree' | 'map-pinned' | 'panel-top' | 'book-up';

export interface NavItem {
  readonly id: string;
  readonly label: string;
  readonly icon: AppIconName;
  readonly route?: string;
  readonly queryParams?: Record<string, string>;
  readonly badge?: string;
  readonly badgeVariant?: NavBadgeVariant;
  readonly disabled?: boolean;
  readonly children?: readonly NavItem[];
}

export interface NavSection {
  readonly id: string;
  readonly title: string;
  readonly items: readonly NavItem[];
}

export interface BreadcrumbItem {
  readonly label: string;
  readonly route?: string;
}
