import * as React from "react";

/* ==== WEB:START ==== Web tier ==== */

export interface WebPageProps { children?: React.ReactNode; className?: string; style?: React.CSSProperties; }

export interface WebButtonProps {
  /** `primary`: the one main action on a view. `default`: any other action. `text`: quiet, for toolbars and app bars. `danger`: destructive, red text, never filled. */
  variant?: 'default' | 'primary' | 'text' | 'danger';
  /** Renders a link that looks like a button. */
  href?: string;
  type?: 'button' | 'submit';
  disabled?: boolean;
  onClick?: (e: React.MouseEvent) => void;
  'aria-label'?: string;
  /** Sentence case, verb first: "Get started". */
  children?: React.ReactNode;
  className?: string;
}

export interface WebAppBarLink { id?: string; label: string; href?: string; /** The page the visitor is on. */ current?: boolean; }
export interface WebAppBarProps {
  /** The site's name. */
  brand: React.ReactNode;
  /** The logo mark, 32 to 40px wide. */
  logo?: React.ReactNode;
  href?: string;
  /** At most six. */
  links?: WebAppBarLink[];
  onNavigate?: (id: string) => void;
  navLabel?: string;
  /** Right side: one or two `WebButton`s. */
  actions?: React.ReactNode;
  className?: string;
}

export interface WebHeroProps {
  /** Small uppercase line above the title. */
  kicker?: React.ReactNode;
  /** The page's one `web-display` title. */
  title: React.ReactNode;
  /** One or two sentences. */
  lead?: React.ReactNode;
  /** One primary `WebButton` and at most one other. */
  actions?: React.ReactNode;
  /** A picture on the right. The logo may go here. */
  art?: React.ReactNode;
  children?: React.ReactNode;
  className?: string;
}

export interface WebSectionProps { /** `web-title`. */ title?: React.ReactNode; /** A link or button at the right of the title. */ action?: React.ReactNode; children?: React.ReactNode; className?: string; }

export interface WebCardProps { title?: React.ReactNode; /** One or two sentences. */ children?: React.ReactNode; /** One `WebButton`. */ action?: React.ReactNode; className?: string; }

export interface WebChipProps { /** On. Shown in neutral `toggle-on`, never blue. */ pressed?: boolean; onClick?: () => void; children?: React.ReactNode; className?: string; }

export interface WebStatusProps { status?: 'success' | 'warning' | 'error' | 'neutral'; /** The status in words. Required: colour alone is not enough. */ children: React.ReactNode; }

export interface WebTableColumn { id: string; label: string; align?: 'left' | 'right'; width?: number | string; /** Numbers and codes. */ mono?: boolean; strong?: boolean; render?: (row: any) => React.ReactNode; }
export interface WebTableProps { columns: WebTableColumn[]; rows: any[]; /** Name for assistive technology. */ label?: string; /** Tighter rows for tools and dashboards. */ dense?: boolean; emptyText?: string; className?: string; }

export interface WebAlertProps { status?: 'info' | 'success' | 'warning' | 'error'; title?: React.ReactNode; children?: React.ReactNode; /** One `WebButton`, variant `text`. */ action?: React.ReactNode; className?: string; }

export interface WebCodeProps { /** Shown before the command. Default "$". `false` hides it. */ prompt?: string | false; /** One line. */ children?: React.ReactNode; className?: string; }

export interface WebTextFieldProps {
  /** Always visible, above the field. */
  label: string;
  value?: string; defaultValue?: string; onChange?: (value: string) => void;
  placeholder?: string; type?: string; multiline?: boolean; rows?: number;
  /** Help under the field. */
  hint?: string;
  /** What is wrong and how to fix it. Replaces the hint. */
  error?: string;
  disabled?: boolean; required?: boolean;
  className?: string; style?: React.CSSProperties;
}

export interface WebFooterProps { /** Copyright or licence line. */ children?: React.ReactNode; links?: Array<{ label: string; href?: string }>; className?: string; }

export const WebPage: React.FC<WebPageProps>;
export const WebButton: React.FC<WebButtonProps>;
export const WebAppBar: React.FC<WebAppBarProps>;
export const WebHero: React.FC<WebHeroProps>;
export const WebSection: React.FC<WebSectionProps>;
export const WebCard: React.FC<WebCardProps> & { Grid: React.FC<{ columns?: number; children?: React.ReactNode }> };
export const WebChip: React.FC<WebChipProps> & { Group: React.FC<{ label?: string; children?: React.ReactNode }> };
export const WebStatus: React.FC<WebStatusProps>;
export const WebTable: React.FC<WebTableProps>;
export const WebAlert: React.FC<WebAlertProps>;
export const WebCode: React.FC<WebCodeProps>;
export const WebTextField: React.FC<WebTextFieldProps>;
export const WebFooter: React.FC<WebFooterProps>;
/* ==== WEB:END ==== */
