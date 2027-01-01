import * as React from "react";

import * as React from 'react';

export type IconName = 'select' | 'move' | 'rotate' | 'scale' | 'play' | 'pause' | 'step' | 'stop' | 'mesh' | 'light' | 'camera' | 'volume' | 'point' | 'audio' | 'particles' | 'script' | 'material' | 'texture' | 'scene' | 'folder' | 'file' | 'add' | 'close' | 'delete' | 'search' | 'filter' | 'more' | 'settings' | 'undo' | 'redo' | 'check' | 'duplicate' | 'refresh' | 'visible' | 'hidden' | 'lock' | 'unlock' | 'warning' | 'error' | 'info' | 'success' | 'chevron-right' | 'chevron-down' | 'grid' | 'sidebar' | 'keyframe' | 'chevron-up' | 'assistant' | 'capture' | 'annotate' | 'mic' | 'send' | 'queue' | 'commit' | 'terminal' | 'record' | 'replay' | 'chevron-left' | 'calendar' | 'import' | 'bolt' | 'cook' | 'wireframe';

export interface StudioIconProps {
  /** Which icon to draw. */
  name: IconName;
  /** Pixel size of the square. Default 16; use 12 only for disclosure chevrons. */
  size?: number;
  /** Accessible name. Give it when the icon stands alone and carries meaning; omit it when a text label or the parent control's aria-label already says it. */
  label?: string;
  className?: string;
}

export interface StudioButtonProps {
  /** Visual weight. `primary` is the one main action of a view; `ghost` has no outline until hovered; `danger` marks an action that destroys data. Default `default`. */
  variant?: 'default' | 'primary' | 'ghost' | 'danger';
  /** In a Dialog, start keyboard focus on this button. */
  autoFocus?: boolean;
  /** Makes the button a toggle and sets its state (tool buttons: Move, Rotate, Scale). */
  pressed?: boolean;
  /** Fill the container's width. */
  block?: boolean;
  disabled?: boolean;
  /** An `Icon` placed before the label. With no children the button is a 24px square and needs an `aria-label`. */
  icon?: React.ReactNode;
  title?: string;
  'aria-label'?: string;
  type?: 'button' | 'submit';
  onClick?: (e: React.MouseEvent) => void;
  /** The label: short, sentence case. */
  children?: React.ReactNode;
}

export interface StudioPanelProps {
  /** Header text, shown uppercase. Omit for a headerless panel. */
  title?: string;
  /** Controls at the right of the header (ghost Buttons). */
  actions?: React.ReactNode;
  /** The header becomes a toggle that hides the body. Use for inspector sections. */
  collapsible?: boolean;
  defaultCollapsed?: boolean;
  /** Inset the body by `space-3`. Leave off for lists and trees that run edge to edge. */
  padded?: boolean;
  className?: string;
  style?: React.CSSProperties;
  children?: React.ReactNode;
}

export interface Tab {
  id: string;
  label: string;
  /** Shows the unsaved-changes dot. */
  dirty?: boolean;
  /** A `Badge` after the label. */
  badge?: React.ReactNode;
  /** Set false to hide the close button on this tab when `onClose` is given. */
  closable?: boolean;
  icon?: React.ReactNode;
}

export interface StudioTabBarProps {
  tabs: Tab[];
  /** The id of the selected tab. */
  active: string;
  onChange?: (id: string) => void;
  /** Give this to show a close button on each tab. */
  onClose?: (id: string) => void;
  /** Accessible name of the tab list. */
  label?: string;
  /** Content at the right end of the bar (view options, counts). */
  trailing?: React.ReactNode;
  className?: string;
}

export interface StudioTreeRowProps {
  label: React.ReactNode;
  /** Nesting level, from 0. Each level indents by `space-4`. */
  depth?: number;
  /** `true` or `false` makes the row a branch with a chevron; leave undefined for a leaf. */
  expanded?: boolean;
  selected?: boolean;
  /** Dim the row: inactive or hidden objects. */
  muted?: boolean;
  /** An `Icon` for the object or file type, before the label. */
  icon?: React.ReactNode;
  /** Right-aligned content: a count, a visibility toggle. */
  trailing?: React.ReactNode;
  /** Make the row draggable. */
  drag?: DragPayload;
  /** Types that can be dropped on this row. */
  accept?: string[];
  /** Called with the dropped data and where it landed. */
  onDrop?: (data: any, where: 'before' | 'inside' | 'after', type: string) => void;
  /** Set false on leaves, so drops are only before or after. */
  dropInside?: boolean;
  tabIndex?: number;
  onSelect?: (e: React.SyntheticEvent) => void;
  onToggle?: () => void;
  className?: string;
}

export interface StudioNumberScrubberProps {
  /** Controlled value. Give `defaultValue` instead to let the field keep its own state. */
  value?: number;
  defaultValue?: number;
  onChange?: (value: number) => void;
  /** Change per pixel dragged and per arrow-key press. Default 0.1. */
  step?: number;
  /** Decimal places shown. Default 2. */
  precision?: number;
  min?: number;
  max?: number;
  /** Shows the axis letter in its axis colour as the drag handle. */
  axis?: 'x' | 'y' | 'z';
  /** A short unit after the value: "m", "deg", "lm". */
  unit?: string;
  /** Outline the field in `error`. */
  invalid?: boolean;
  /** Accessible name when there is no axis. */
  label?: string;
  'aria-label'?: string;
  disabled?: boolean;
  className?: string;
  style?: React.CSSProperties;
}

export interface StudioVectorFieldProps {
  /** The property name: "Position", "Rotation", "Scale". */
  label?: string;
  /** Controlled value, one number per axis. Give `defaultValue` instead to let the field keep its own state. */
  value?: number[];
  defaultValue?: number[];
  onChange?: (value: number[]) => void;
  /** Which axes to show. Default `['x','y','z']`. */
  axes?: Array<'x' | 'y' | 'z'>;
  step?: number;
  precision?: number;
  disabled?: boolean;
  className?: string;
}

export interface StudioCheckboxProps {
  /** Controlled state. Give `defaultChecked` instead to let the box keep its own state. */
  checked?: boolean;
  defaultChecked?: boolean;
  /** Shows a dash: some, but not all, of the selected objects have the option on. */
  indeterminate?: boolean;
  onChange?: (checked: boolean) => void;
  disabled?: boolean;
  /** Needed when there are no children. */
  'aria-label'?: string;
  className?: string;
  /** The label, to the right of the box. */
  children?: React.ReactNode;
}

export interface StudioTextFieldProps {
  value?: string;
  defaultValue?: string;
  onChange?: (value: string) => void;
  placeholder?: string;
  /** Accessible name. Always give one; the placeholder is not a label. */
  label?: string;
  /** An `Icon` at the left, such as `search`. */
  icon?: React.ReactNode;
  /** Set the text in mono: paths, identifiers, expressions. */
  mono?: boolean;
  /** Outline the field in `error`. Pair with the Field's `error` text. */
  invalid?: boolean;
  /** A text area instead of a single line. */
  multiline?: boolean;
  /** Visible lines when `multiline`. Default 3. */
  rows?: number;
  onBlur?: (e: React.FocusEvent) => void;
  type?: string;
  disabled?: boolean;
  onKeyDown?: (e: React.KeyboardEvent) => void;
  className?: string;
  style?: React.CSSProperties;
}

export interface MenuItem {
  id?: string;
  /** Title-style capitalization, verb first for commands. End with an ellipsis when more input is needed. */
  label?: React.ReactNode;
  /** Shown right-aligned in mono: "Ctrl+S". */
  shortcut?: string;
  /** An `Icon`. Give icons to every item in a group, or to none. */
  icon?: React.ReactNode;
  /** `true` or `false` makes the item a toggle and shows a checkmark when on. */
  checked?: boolean;
  /** Dimmed and not selectable. Prefer this to removing the item. */
  disabled?: boolean;
  /** A submenu. One level only. */
  items?: MenuItem[];
  /** A dividing line between groups; give no other field. */
  separator?: boolean;
  /** A small uppercase group title; give no other field. */
  heading?: string;
}

export interface StudioMenuProps {
  items: MenuItem[];
  onSelect?: (id: string, item: MenuItem) => void;
  /** Called on Escape. The parent closes the menu and restores focus. */
  onClose?: () => void;
  /** Focus the first item on mount. Set it when the menu opens from a click or key press. */
  autoFocus?: boolean;
  /** Accessible name. */
  label?: string;
  className?: string;
  style?: React.CSSProperties;
}

export interface DropdownOption {
  value: string | number;
  label: string;
  icon?: React.ReactNode;
  disabled?: boolean;
}

export interface StudioDropdownProps {
  options: DropdownOption[];
  /** Controlled value. Give `defaultValue` instead to let the control keep its own state. */
  value?: string | number;
  defaultValue?: string | number;
  onChange?: (value: string | number) => void;
  /** The property name, for assistive tech: "Light type". */
  label?: string;
  /** Outline the control in `error`. */
  invalid?: boolean;
  placeholder?: string;
  disabled?: boolean;
  className?: string;
  style?: React.CSSProperties;
}

export interface MenuBarMenu {
  id: string;
  /** One word, title case: File, Edit, View. */
  label: string;
  items: MenuItem[];
}

export interface StudioMenuBarProps {
  menus: MenuBarMenu[];
  onSelect?: (id: string, item: MenuItem) => void;
  /** Open this menu on mount. For previews and screenshots only. */
  defaultOpen?: string;
  label?: string;
  className?: string;
}

export interface StudioToolbarProps {
  /** Left zone: sidebar toggle, then the title of the open scene or document. Always visible. */
  leading?: React.ReactNode;
  /** Centre zone: the tools and controls used most. */
  center?: React.ReactNode;
  /** Right zone: search, then the one primary action. Always visible. */
  trailing?: React.ReactNode;
  /** Accessible name. */
  label?: string;
  className?: string;
}

export interface TimelineTrack {
  id: string;
  label: string;
  /** Frames that hold a key on this track. */
  keys?: number[];
  /** Nesting level in the label column, from 0. */
  depth?: number;
  /** `true` or `false` makes the label row a branch with a chevron. */
  expanded?: boolean;
  /** Colours the keys with the axis colour. The label must name the axis too. */
  axis?: 'x' | 'y' | 'z';
  /** A parent row whose keys only summarise its children. Drawn in `text-muted`. */
  summary?: boolean;
  icon?: React.ReactNode;
  muted?: boolean;
}

export interface StudioTimelineProps {
  tracks: TimelineTrack[];
  /** Last frame. Default 120. */
  length?: number;
  /** Frames per second, used for the time readout and tick spacing. Default 24. */
  fps?: number;
  /** Controlled current frame. Give `defaultCurrent` instead to let the timeline keep its own state. */
  current?: number;
  defaultCurrent?: number;
  /** Called while the playhead is dragged or moved with the arrow keys. */
  onScrub?: (frame: number) => void;
  selectedTrack?: string;
  onSelectTrack?: (id: string) => void;
  onToggleTrack?: (id: string) => void;
  selectedKey?: { track: string; frame: number };
  onSelectKey?: (key: { track: string; frame: number }) => void;
  /** Ruler labels in frames (default) or seconds. */
  format?: 'frames' | 'time';
  /** Width of the label column in px. Default 168. */
  labelWidth?: number;
  /** Accessible name of the ruler. */
  label?: string;
  className?: string;
  style?: React.CSSProperties;
}

export interface StudioFieldProps {
  /** The property name. Leave empty for a checkbox row. */
  label?: React.ReactNode;
  /** Width of the label column in px. Prefer setting it once on the `Form`. */
  labelWidth?: number;
  /** A line of help under the control. */
  hint?: React.ReactNode;
  /** What is wrong with the value. Replaces the hint; set `invalid` on the control too. */
  error?: React.ReactNode;
  className?: string;
  /** The control, or plain text for a read-only value. */
  children?: React.ReactNode;
}

export interface StudioSeparatorProps {
  /** Optional group title, shown uppercase. */
  label?: string;
  className?: string;
}

export interface RadioOption { value: string | number; label: string; disabled?: boolean; }

export interface StudioRadioGroupProps {
  options: RadioOption[];
  value?: string | number;
  defaultValue?: string | number;
  onChange?: (value: string | number) => void;
  /** Accessible name of the group. */
  label?: string;
  /** Default `vertical`. */
  direction?: 'vertical' | 'horizontal';
  disabled?: boolean;
  name?: string;
  className?: string;
}

export interface StudioSliderProps {
  value?: number;
  defaultValue?: number;
  onChange?: (value: number) => void;
  /** Default 0. */
  min?: number;
  /** Default 1. */
  max?: number;
  /** Default one hundredth of the range. */
  step?: number;
  precision?: number;
  unit?: string;
  /** Accessible name. */
  label?: string;
  /** Show the value to the right. Default true. */
  showValue?: boolean;
  /** Draw the filled part of the rail. Default true. */
  fill?: boolean;
  /** Style for the rail, for scales that are themselves a picture (hue). */
  railStyle?: React.CSSProperties;
  disabled?: boolean;
  className?: string;
  style?: React.CSSProperties;
}

export interface ListBoxOption { value: string | number; label: string; icon?: React.ReactNode; trailing?: React.ReactNode; disabled?: boolean; }

export interface StudioListBoxProps {
  options: ListBoxOption[];
  /** One value, or an array when `multiple`. */
  value?: string | number | Array<string | number>;
  defaultValue?: string | number | Array<string | number>;
  onChange?: (value: any) => void;
  multiple?: boolean;
  /** Rows shown before the list scrolls. */
  rows?: number;
  /** Accessible name. */
  label?: string;
  className?: string;
  style?: React.CSSProperties;
}

export interface StudioColorFieldProps {
  /** Hex string: "#ffd9a0", or eight digits with `alpha`. */
  value?: string;
  /** Add an opacity slider. */
  alpha?: boolean;
  /** Add an intensity field in stops, for colours brighter than white. */
  hdr?: boolean;
  intensity?: number;
  defaultIntensity?: number;
  onIntensity?: (stops: number) => void;
  defaultValue?: string;
  onChange?: (hex: string) => void;
  /** The property name, for assistive tech. */
  label?: string;
  disabled?: boolean;
  className?: string;
  style?: React.CSSProperties;
}

export interface StudioProgressBarProps {
  /** 0 to 1. Leave out when the length is unknown. */
  value?: number;
  /** What is happening, naming the step. */
  label?: React.ReactNode;
  /** Show the percentage. Default true. */
  showValue?: boolean;
  /** Recolour the fill when the task has ended. */
  status?: 'error' | 'success';
  /** Label, bar and percentage on one line. */
  inline?: boolean;
  'aria-label'?: string;
  className?: string;
  style?: React.CSSProperties;
}

export interface StudioPlotProps {
  values: number[];
  /** Default `line`. */
  type?: 'line' | 'bars';
  /** Fix the scale. Defaults to the data's range, from zero. */
  min?: number;
  max?: number;
  /** Height in px. Default 48. */
  height?: number;
  /** Name of the series, top left. */
  label?: string;
  /** Latest reading as text, top right: "4.2 ms". */
  overlay?: React.ReactNode;
  unit?: string;
  precision?: number;
  /** Draws a dashed limit line at this value. */
  threshold?: number;
  /** Names the limit line. Required with `threshold`. */
  thresholdLabel?: string;
  className?: string;
  style?: React.CSSProperties;
}

export interface TableColumn {
  id: string;
  label: string;
  width?: number | string;
  align?: 'left' | 'right';
  mono?: boolean;
  sortable?: boolean;
  /** Cells can be edited in place. */
  editable?: boolean;
  /** Set false to leave this column out of the filter row. */
  filterable?: boolean;
  /** Custom cell content. */
  render?: (row: any) => React.ReactNode;
}

export interface TableSort { id: string; dir: 'asc' | 'desc'; }

export interface StudioTableProps {
  columns: TableColumn[];
  /** Each row needs a unique `id` and one value per column id. */
  rows: Array<{ id: string | number; [key: string]: any }>;
  /** Controlled sort; you sort the rows. Give `defaultSort` to let the table sort them. */
  sort?: TableSort | null;
  defaultSort?: TableSort;
  onSort?: (sort: TableSort) => void;
  /** One row id, or an array with `multiple`. */
  selected?: string | number | Array<string | number>;
  defaultSelected?: string | number | Array<string | number>;
  onSelect?: (selected: any, row: any) => void;
  /** Allow several selected rows, with Ctrl-click and Shift-click. */
  multiple?: boolean;
  /** Show a column chooser in the header. */
  hideable?: boolean;
  /** Make rows draggable. */
  rowDrag?: (row: any) => DragPayload;
  /** Column id to group rows by, under collapsible headers. */
  groupBy?: string;
  /** Let people drag headers to reorder columns. */
  reorderable?: boolean;
  onReorder?: (columnIds: string[]) => void;
  /** Draw only the rows in view. Needs `rowsVisible` or a fixed height. */
  virtual?: boolean;
  /** Let people drag column edges. */
  resizable?: boolean;
  /** Show a row of filter fields under the header. */
  filterable?: boolean;
  /** Called when an editable cell is committed. */
  onEdit?: (rowId: string | number, columnId: string, value: string | number) => void;
  /** Shown when filters leave no rows. */
  emptyText?: string;
  /** Alternate row shades. Default true. */
  striped?: boolean;
  /** Body rows shown before the table scrolls. */
  rowsVisible?: number;
  /** Accessible name. */
  label?: string;
  className?: string;
  style?: React.CSSProperties;
}

export interface StudioTooltipProps {
  /** The command's name, or the title of a rich tooltip. A brief phrase, no full stop. */
  text?: string;
  /** Makes it a rich tooltip: a short explanation that may hold `Tooltip.Term`s. A rich tooltip locks. */
  content?: React.ReactNode;
  /** How long a rich tooltip must stay open before it locks, in ms. Default 1200. 0 never locks. */
  lockAfter?: number;
  /** Width of a rich tooltip in px. Default 280. */
  width?: number;
  /** Show already locked. For previews and screenshots only. */
  defaultLocked?: boolean;
  /** Shown after the text in mono: "W". */
  shortcut?: string;
  /** Hover delay in ms. Default 500. */
  delay?: number;
  /** Show on mount. For previews and screenshots only. */
  defaultOpen?: boolean;
  /** Exactly one control. */
  children?: React.ReactNode;
}

export interface StudioDialogProps {
  open: boolean;
  /** The question, in plain words. */
  title: string;
  /** Buttons, Cancel first, the action last. Each names its action. A safe action is `primary`; a destructive one is `danger` and never `primary`. */
  actions?: React.ReactNode;
  /** Called on Escape. Close the dialog and treat it as Cancel. */
  onClose?: () => void;
  /** Warns about loss; announced at once by assistive tech. */
  alert?: boolean;
  /** Clicking outside also closes. Only for dialogs with nothing to lose. */
  dismissable?: boolean;
  /** Width in px. Default 360. */
  width?: number;
  className?: string;
  /** What will happen, and whether it can be undone. */
  children?: React.ReactNode;
}

export interface StudioContextMenuProps {
  items: MenuItem[];
  onSelect?: (id: string, item: MenuItem) => void;
  label?: string;
  /** The rows or area the commands act on. */
  children?: React.ReactNode;
}

export interface StudioWindowProps {
  /** One to three words, sentence case. */
  title: React.ReactNode;
  icon?: React.ReactNode;
  /** A short state mark after the title: "Paused", "Read only". */
  tag?: string;
  /** Extra controls in the title bar. */
  actions?: React.ReactNode;
  /** Top-left corner inside the positioned ancestor. Default 16, 16. */
  defaultPosition?: { x: number; y: number };
  /** Default 280. */
  width?: number;
  height?: number;
  /** Show a resize grip at the bottom-right corner. */
  resizable?: boolean;
  /** Default true. */
  collapsible?: boolean;
  defaultCollapsed?: boolean;
  /** Give this to show a close button. */
  onClose?: () => void;
  /** Inset the body by `space-3`. */
  padded?: boolean;
  /** Stays at the bottom while the content scrolls: a message box, or the window's buttons. */
  footer?: React.ReactNode;
  className?: string;
  style?: React.CSSProperties;
  children?: React.ReactNode;
}

/** A box has `w` and `h`; a pin has only `x` and `y`. All in percent of the frame. */
export interface AnnotatorMark { x: number; y: number; w?: number; h?: number; }

export interface StudioAnnotatorProps {
  marks: AnnotatorMark[];
  onChange?: (marks: AnnotatorMark[]) => void;
  /** Show marks without letting them be added or removed. */
  readOnly?: boolean;
  className?: string;
  style?: React.CSSProperties;
  /** The captured frame. */
  children?: React.ReactNode;
}

export interface AssistantChange { file: string; added: number; removed: number; }

export interface AssistantMessage {
  id: string | number;
  role: 'note' | 'agent';
  time?: string;
  text?: React.ReactNode;
  /** Notes: the screenshot thumbnail. */
  shot?: React.ReactNode;
  /** Notes: how many marks are on the screenshot. */
  marks?: number;
  /** Notes: labels of what was sent with it. */
  context?: string[];
  /** Notes: `queued` or `sent`. Agent: `working`, `done`, `failed` or `reverted`. */
  status?: 'queued' | 'sent' | 'working' | 'done' | 'failed' | 'reverted';
  /** Agent: the step it is on, or the one-line outcome. */
  activity?: string;
  /** Agent: files it changed. */
  changes?: AssistantChange[];
  /** Agent: the commit it made. */
  commit?: string;
}

export interface AssistantContext {
  id: string;
  /** What is sent: "Game state". */
  label: string;
  /** Specifics, in mono: "seed, camera, save". */
  detail?: string;
  on?: boolean;
}

export interface StudioAssistantProps {
  messages: AssistantMessage[];
  /** The captured frame for the note being written, as a thumbnail. */
  shot?: React.ReactNode;
  /** Marks on that frame. */
  marks?: number;
  /** Everything that will be sent with the note, each with a checkbox. */
  context?: AssistantContext[];
  onToggleContext?: (id: string, on: boolean) => void;
  onSend?: (text: string) => void;
  /** Give this to show the Queue button. */
  onQueue?: (text: string) => void;
  /** Number of queued notes. */
  queued?: number;
  onSendQueue?: () => void;
  /** Shown while the game is held for a capture: "Paused at frame 1,482 · 61.75 s". */
  paused?: React.ReactNode;
  /** Give this to show Resume beside the paused line. */
  onResume?: () => void;
  /** Capture, or retake, the frame. */
  onCapture?: () => void;
  onAnnotate?: () => void;
  onRemoveShot?: () => void;
  /** Give this to show the record button. */
  onVoice?: () => void;
  recording?: boolean;
  onStop?: (id: string | number) => void;
  onRevert?: (id: string | number) => void;
  onRetry?: (id: string | number) => void;
  placeholder?: string;
  /** Shown when there are no messages. */
  empty?: React.ReactNode;
  /** Replaces the default AI notice under the composer. */
  disclaimer?: React.ReactNode;
  className?: string;
  style?: React.CSSProperties;
}

export interface SegmentOption { value: string | number; label: string; icon?: React.ReactNode; shortcut?: string; disabled?: boolean; }

export interface StudioSegmentedControlProps {
  options: SegmentOption[];
  value?: string | number;
  defaultValue?: string | number;
  onChange?: (value: string | number) => void;
  /** Accessible name of the group. */
  label?: string;
  /** Show icons only; each label becomes the accessible name and tooltip. */
  iconOnly?: boolean;
  disabled?: boolean;
  className?: string;
}

export interface StudioPopoverProps {
  /** The Button that opens it. */
  trigger: React.ReactNode;
  /** Small uppercase heading. */
  title?: string;
  /** Accessible name when there is no title. */
  label?: string;
  /** Width in px. Default 240. */
  width?: number;
  onOpenChange?: (open: boolean) => void;
  className?: string;
  /** About six controls at most. */
  children?: React.ReactNode;
}

export interface AutocompleteOption { value: string | number; label: string; detail?: string; icon?: React.ReactNode; }

export interface StudioAutocompleteProps {
  options: AutocompleteOption[];
  /** One value, or an array with `multiple`. */
  value?: string | number | Array<string | number>;
  defaultValue?: string | number | Array<string | number>;
  onChange?: (value: any, option: AutocompleteOption | null) => void;
  /** Hold several values, shown as removable chips. */
  multiple?: boolean;
  /** Accept a dragged item of this type whose value, name or id matches an option. */
  dropType?: string | string[];
  /** Accessible name. */
  label?: string;
  placeholder?: string;
  /** Shown at the left when nothing is chosen, such as `search`. */
  icon?: React.ReactNode;
  /** Most suggestions shown at once. Default 8. */
  maxRows?: number;
  /** Default "No matches". */
  emptyText?: string;
  invalid?: boolean;
  disabled?: boolean;
  className?: string;
  style?: React.CSSProperties;
}

export interface StudioNoticeProps {
  /** Default `info`. */
  status?: 'info' | 'success' | 'warning' | 'error';
  title?: string;
  /** One Button that fixes or follows up. */
  action?: React.ReactNode;
  /** Give this to show a dismiss button. */
  onDismiss?: () => void;
  className?: string;
  /** What is wrong and what to do. */
  children?: React.ReactNode;
}

export interface BreadcrumbItem { id: string | number; label: string; icon?: React.ReactNode; }

export interface StudioBreadcrumbsProps {
  /** From the root to the current place. */
  items: BreadcrumbItem[];
  onSelect?: (id: string | number) => void;
  /** Items shown before the middle folds into a menu. Default 4. */
  max?: number;
  /** Accessible name. Default "Path". */
  label?: string;
  className?: string;
}

export interface StudioChipProps {
  icon?: React.ReactNode;
  /** Makes the chip a filter toggle, with `selected`. */
  onClick?: () => void;
  selected?: boolean;
  /** Give this to show a remove button. */
  onRemove?: () => void;
  /** A number after the label. */
  count?: number;
  /** Colours the count. */
  status?: 'error' | 'warning' | 'success';
  disabled?: boolean;
  className?: string;
  /** One or two words. */
  children?: React.ReactNode;
}

export interface StudioBadgeProps {
  /** Nothing shows for zero. */
  count?: number;
  /** Above this the badge shows "99+". Default 99. */
  max?: number;
  /** A dot with no number. */
  dot?: boolean;
  status?: 'error' | 'warning' | 'success';
  /** The number and the noun, for assistive tech: "3 errors". */
  label?: string;
  /** A control to pin the badge to. Omit to use the badge inline. */
  children?: React.ReactNode;
}

export interface StudioSpinnerProps {
  /** What is happening. Default "Working". */
  label?: string;
  /** Pixel size. Default 16; use 12 in rows and buttons. */
  size?: number;
  className?: string;
}

export interface StudioDropZoneProps {
  onDrop?: (files: File[]) => void;
  /** Empty-state text. Default "Drop files here to import". */
  label?: string;
  /** What is accepted: "Models, textures, audio". */
  hint?: string;
  /** Shown over the area while files are dragged in. Default "Drop to import". */
  overLabel?: string;
  /** Default "Choose files…". */
  browseLabel?: string;
  /** File input `accept` string. */
  accept?: string;
  /** Default true. */
  multiple?: boolean;
  /** Force the drop state. For previews only. */
  active?: boolean;
  className?: string;
  style?: React.CSSProperties;
  /** The content files are dropped onto, or a function that receives `{ browse }` to open the file chooser. Omit for the empty state. */
  children?: React.ReactNode | ((zone: { browse: () => void }) => React.ReactNode);
}

export interface StudioDateFieldProps {
  /** `YYYY-MM-DD`, `YYYY-MM-DDTHH:MM` with `time`, or `[start, end]` with `range`. */
  value?: string | [string, string];
  defaultValue?: string | [string, string];
  onChange?: (value: any) => void;
  /** Pick a start and an end date. */
  range?: boolean;
  /** Also choose hour and minute. */
  time?: boolean;
  /** First day of the week, 0 for Sunday. Default 1. */
  weekStart?: number;
  /** Accessible name. */
  label?: string;
  invalid?: boolean;
  disabled?: boolean;
  className?: string;
  style?: React.CSSProperties;
}

export interface DragPayload { type: string; data: any; label?: string; }

export interface StudioDragSourceProps {
  /** A plain noun: `asset`, `object`, `material`. */
  type: string;
  /** Handed to the target's `onDrop`. */
  data: any;
  /** Shown on the drag image. */
  label?: string;
  disabled?: boolean;
  title?: string;
  className?: string;
  children?: React.ReactNode;
}

export interface StudioDropTargetProps {
  /** Types this target reacts to. Omit to accept anything. */
  accept?: string | string[];
  onDrop?: (data: any, type: string) => void;
  /** A few words shown over the target while a match is held over it. */
  overLabel?: string;
  /** Accessible name. */
  label?: string;
  className?: string;
  style?: React.CSSProperties;
  children?: React.ReactNode;
}

export interface DockPanel { id: string; title: string; content: React.ReactNode; icon?: React.ReactNode; badge?: React.ReactNode; }
export interface DockZone { tabs: string[]; active?: string; size: number; }
export interface DockState { left: DockZone; right: DockZone; bottom: DockZone; floating: Array<{ id: string; x: number; y: number; w?: number; h?: number }>; }

export interface StudioDockLayoutProps {
  panels: DockPanel[];
  layout?: DockState;
  defaultLayout?: DockState;
  onLayoutChange?: (layout: DockState) => void;
  /** Hide a dock without emptying it. */
  collapsed?: { left?: boolean; right?: boolean; bottom?: boolean };
  className?: string;
  style?: React.CSSProperties;
  /** The game view. */
  children?: React.ReactNode;
}

export interface StudioFormProps {
  /** Width of the label column for every Field inside, in px. Default 72. */
  labelWidth?: number;
  /** Accessible name of the group. */
  label?: string;
  className?: string;
  style?: React.CSSProperties;
  /** Fields and VectorFields. */
  children?: React.ReactNode;
}

export interface ConsoleEntry {
  id?: string | number;
  /** Shown in mono: "19:04:12". */
  time?: string;
  /** Typed input: `command`. Its plain output: `result`. A failed command: `error`. Session notices: `info`. People: `chat`. */
  level?: 'command' | 'result' | 'error' | 'info' | 'warn' | 'ok' | 'chat';
  text: React.ReactNode;
  /** Chat only. */
  author?: string;
  /** Chat only: the channel id it was sent to. */
  channel?: string;
}

export interface DiagnosticEntry {
  id?: string | number;
  time?: string;
  /** `ok` counts as info. */
  level?: 'error' | 'warn' | 'info' | 'ok';
  text: React.ReactNode;
  /** File and line, or subsystem. */
  source?: string;
  /** Stack trace or full message, shown when the line is opened. */
  detail?: string;
  /** Collapsed repeats. */
  count?: number;
}

export interface StudioDiagnosticsProps {
  entries: DiagnosticEntry[];
  /** Give this to show the clear button. */
  onClear?: () => void;
  /** Give this to show "Open source" on entries with a source. */
  onOpen?: (entry: DiagnosticEntry) => void;
  /** Give this to show "Ask assistant". */
  onAsk?: (entry: DiagnosticEntry) => void;
  /** Replaces the clipboard write. */
  onCopy?: (text: string, entry: DiagnosticEntry) => void;
  className?: string;
  style?: React.CSSProperties;
}

export interface ConsoleCommand { name: string; usage?: string; hint?: string; }

export interface StudioConsoleProps {
  entries: ConsoleEntry[];
  onSubmit?: (text: string, mode: 'command' | 'chat', channel?: string) => void;
  /** Chat channels. Adds a send-to picker and a channel filter. */
  channels?: Array<{ id: string; label: string }>;
  channel?: string;
  defaultChannel?: string;
  onChannel?: (id: string) => void;
  /** People who can be mentioned with @. */
  users?: Array<{ name: string; role?: string }>;
  /** Your own name, so lines that mention you stand out. */
  me?: string;
  /** Known commands, for completion. */
  commands?: ConsoleCommand[];
  mode?: 'command' | 'chat';
  defaultMode?: 'command' | 'chat';
  onModeChange?: (mode: 'command' | 'chat') => void;
  /** Set false for a command-only console. */
  chat?: boolean;
  /** Give this to show the clear button. */
  onClear?: () => void;
  placeholder?: string;
  chatPlaceholder?: string;
  className?: string;
  style?: React.CSSProperties;
}

export interface Asset {
  id: string | number;
  name: string;
  /** Icon name for its type: `mesh`, `texture`, `audio`. */
  icon?: IconName;
  type?: string;
  /** Path of the raw file it is cooked from. */
  raw?: string;
  rawSize?: string;
  cookedSize?: string;
  /** `stale`: the raw file is newer than the cooked one. `waiting`: cooked, but not swapped into the running game yet. `restart`: can only load on the next run. */
  state: 'cooked' | 'stale' | 'raw' | 'cooking' | 'failed' | 'waiting' | 'restart';
  /** 0 to 1 while cooking. */
  progress?: number;
  cookedAt?: string;
  /** When it was last swapped into the running game. */
  reloadedAt?: string;
  /** True for a few seconds after a swap, so the row reads "Reloaded just now". */
  justReloaded?: boolean;
  /** Why the last cook failed. */
  error?: string;
}

export interface StudioAssetBrowserProps {
  assets: Asset[];
  onCook?: (ids: Array<string | number>) => void;
  hotReload?: boolean;
  /** Give this to show the hot reload toggle. */
  onHotReload?: (on: boolean) => void;
  /** Swap in assets that are waiting. Shows "Reload N now" when any are. */
  onReload?: (ids: Array<string | number>) => void;
  selected?: string | number;
  onSelect?: (id: string | number, asset: Asset) => void;
  /** Folder trail, root first. */
  path?: BreadcrumbItem[];
  onNavigate?: (id: string | number) => void;
  /** Cook targets. Omit to hide the picker. */
  platforms?: DropdownOption[];
  platform?: string | number;
  onPlatform?: (value: string | number) => void;
  /** Raw files dropped onto the list. */
  onDrop?: (files: File[]) => void;
  className?: string;
  style?: React.CSSProperties;
}

export const StudioIcon: React.FC<StudioIconProps> & { names: IconName[] };
export const StudioCheckbox: React.FC<StudioCheckboxProps>;
export const StudioTextField: React.FC<StudioTextFieldProps>;
export const StudioDropdown: React.FC<StudioDropdownProps>;
export const StudioMenu: React.FC<StudioMenuProps>;
export const StudioMenuBar: React.FC<StudioMenuBarProps>;
export const StudioToolbar: React.FC<StudioToolbarProps> & { Group: React.FC<{ label?: string; children?: React.ReactNode }>; Title: React.FC<{ children?: React.ReactNode }> };
export const StudioTimeline: React.FC<StudioTimelineProps>;
export const StudioField: React.FC<StudioFieldProps>;
export const StudioSeparator: React.FC<StudioSeparatorProps>;
export const StudioRadioGroup: React.FC<StudioRadioGroupProps>;
export const StudioSlider: React.FC<StudioSliderProps>;
export const StudioListBox: React.FC<StudioListBoxProps>;
export const StudioColorField: React.FC<StudioColorFieldProps>;
export const StudioProgressBar: React.FC<StudioProgressBarProps>;
export const StudioPlot: React.FC<StudioPlotProps>;
export const StudioTable: React.FC<StudioTableProps>;
export interface TooltipTermProps {
  /** Title of the nested tooltip. */
  title?: string;
  /** Body of the nested tooltip. May hold further terms. */
  content: React.ReactNode;
  lockAfter?: number;
  delay?: number;
  width?: number;
  defaultOpen?: boolean;
  defaultLocked?: boolean;
  /** The word or phrase in the sentence. */
  children?: React.ReactNode;
}
export const StudioTooltip: React.FC<StudioTooltipProps> & { Term: React.FC<TooltipTermProps> };

export interface HotReloadEvent {
  id: string | number;
  /** Clock time, "19:06:02". */
  time: string;
  /** The asset's name as the Assets panel shows it. */
  asset: string;
  result: 'reloaded' | 'failed' | 'reloading' | 'waiting' | 'restart';
  /** How long the cook and swap took, in ms. */
  ms?: number;
  /** Why it failed, in a few words: "Line 48: unknown symbol". */
  error?: string;
}
export interface StudioHotReloadProps {
  /** Whether changed raw files are cooked and swapped in as they change. */
  on: boolean;
  onToggle?: (on: boolean) => void;
  /** Assets being cooked or swapped right now. */
  busy?: number;
  /** Changed assets that have not been swapped in: hot reload is off, or they cannot swap while the game runs. */
  waiting?: number;
  /** Assets whose latest reload failed and are still running their last good version. */
  failing?: number;
  /** The most recent success. Shown in the status bar for `flashMs`, then the control goes back to "Hot reload on". */
  last?: { id?: string | number; asset: string; time?: string; ms?: number } | null;
  /** How long `last` stays in the status bar, in ms. Default 5000. */
  flashMs?: number;
  /** Newest first. The popover shows the first `max` (default 8). */
  events?: HotReloadEvent[];
  max?: number;
  /** What is being watched, as a phrase: "214 files in Raw/". */
  watching?: string;
  /** Swap in everything that is waiting. */
  onReloadNow?: () => void;
  /** "Show" on a failed event: take the person to the error. */
  onShow?: (event: HotReloadEvent) => void;
  width?: number;
}
export const StudioHotReload: React.FC<StudioHotReloadProps>;
export const StudioDialog: React.FC<StudioDialogProps>;
export const StudioContextMenu: React.FC<StudioContextMenuProps>;
export const StudioWindow: React.FC<StudioWindowProps>;
export const StudioAnnotator: React.FC<StudioAnnotatorProps>;
export const StudioAssistant: React.FC<StudioAssistantProps>;
export const StudioSegmentedControl: React.FC<StudioSegmentedControlProps>;
export const StudioPopover: React.FC<StudioPopoverProps>;
export const StudioAutocomplete: React.FC<StudioAutocompleteProps>;
export const StudioNotice: React.FC<StudioNoticeProps>;
export const StudioBreadcrumbs: React.FC<StudioBreadcrumbsProps>;
export const StudioChip: React.FC<StudioChipProps> & { Group: React.FC<{ label?: string; children?: React.ReactNode }> };
export const StudioBadge: React.FC<StudioBadgeProps>;
export const StudioSpinner: React.FC<StudioSpinnerProps>;
export const StudioDropZone: React.FC<StudioDropZoneProps>;
export const StudioDateField: React.FC<StudioDateFieldProps>;
export const StudioDragSource: React.FC<StudioDragSourceProps>;
export const StudioDropTarget: React.FC<StudioDropTargetProps>;
export const StudioDockLayout: React.FC<StudioDockLayoutProps>;
export const StudioForm: React.FC<StudioFormProps>;
export const StudioConsole: React.FC<StudioConsoleProps>;
export const StudioDiagnostics: React.FC<StudioDiagnosticsProps>;
export const StudioAssetBrowser: React.FC<StudioAssetBrowserProps>;
export const StudioButton: React.FC<StudioButtonProps>;
export const StudioPanel: React.FC<StudioPanelProps>;
export const StudioTabBar: React.FC<StudioTabBarProps>;
export const StudioTreeRow: React.FC<StudioTreeRowProps>;
export const StudioNumberScrubber: React.FC<StudioNumberScrubberProps>;
export const StudioVectorField: React.FC<StudioVectorFieldProps>;

/* ---- Studio: making assets with AI ---- */
export interface StudioStep { id: string; label: string; /** Short muted text after the label, such as "4 takes". */ note?: string; }
export interface StudioStepsProps {
  steps: StudioStep[];
  /** Id of the step the person is on. Steps before it show as done. */
  current: string;
  /** Lets the person go back to a finished step. Steps ahead can never be clicked. */
  onSelect?: (id: string) => void;
  label?: string;
  className?: string;
}
export const StudioSteps: React.FC<StudioStepsProps>;

export interface StudioPromptProps {
  value?: string;
  onChange?: (value: string) => void;
  /** What is being described: "Describe the sound". */
  label?: string;
  placeholder?: string;
  /** Short phrases the person can add with one click, such as "no reverb". */
  suggestions?: string[];
  /** Longest description the service accepts. Default 450. */
  maxLength?: number;
  rows?: number;
  /** Name of the service that will make it. Shown beside "Made by AI". */
  service?: string;
  /** Controls for this kind of asset (length, how many takes), usually `StudioField` rows. */
  settings?: React.ReactNode;
  /** What pressing Generate will spend, in plain words: "4 takes, about 40 credits". */
  cost?: string;
  onGenerate?: () => void;
  generateLabel?: string;
  /** Generate is the primary button. Pass false once another button on screen has become the next step, such as "Add to game". Default true. */
  primary?: boolean;
  /** Work is under way: the description locks and Generate becomes a progress bar with Cancel. */
  generating?: boolean;
  /** 0 to 1. Leave out when the service does not report progress. */
  progress?: number;
  progressLabel?: string;
  onCancel?: () => void;
  /** Why the last attempt failed and what to do, in plain words. */
  error?: string;
  disabled?: boolean;
  className?: string;
}
export const StudioPrompt: React.FC<StudioPromptProps>;

export interface StudioWaveformMarker { at: number; label: string; }
export interface StudioWaveformProps {
  /** Loudness over time, each 0 to 1. Any count; about 200 is plenty. */
  peaks: number[];
  /** Length in seconds. */
  duration: number;
  /** Playhead, in seconds. */
  position?: number;
  playing?: boolean;
  /** Adds a play button and the Space shortcut. */
  onPlayToggle?: () => void;
  onSeek?: (seconds: number) => void;
  /** The part to keep, [start, end] in seconds. Outside it is dimmed. */
  trim?: [number, number];
  /** Adds drag handles for the start and end. */
  onTrim?: (trim: [number, number]) => void;
  /** The part that repeats, for music: [start, end] in seconds. */
  loop?: [number, number];
  /** Named points, such as "Intro" and "Outro". */
  markers?: StudioWaveformMarker[];
  label?: string;
  /** Buttons at the right of the bar above the plot. */
  actions?: React.ReactNode;
  height?: number;
  className?: string;
}
export const StudioWaveform: React.FC<StudioWaveformProps>;

export interface StudioTake {
  id: string;
  /** "Take A". */
  name: string;
  /** Seconds. Leave out for takes that are not sound. */
  duration?: number;
  peaks?: number[];
  /** The person wants this one. */
  kept?: boolean;
  /** Short muted text after the name, such as "from Take B". */
  note?: string;
  /** A small picture shown in place of the waveform, for takes that are not sound. */
  thumb?: React.ReactNode;
  /** Short mono fact shown when there is no duration, such as "1,240 triangles". */
  info?: string;
}
export interface StudioTakesProps {
  takes: StudioTake[];
  selected?: string;
  onSelect?: (id: string) => void;
  /** Id of the take that is playing. */
  playing?: string;
  onPlay?: (id: string) => void;
  onKeep?: (id: string) => void;
  /** Ask for more takes like this one. */
  onVary?: (id: string) => void;
  onDiscard?: (id: string) => void;
  /** How many takes are still being made; shown as waiting rows. */
  generating?: number;
  emptyText?: string;
  label?: string;
  className?: string;
}
export const StudioTakes: React.FC<StudioTakesProps>;

export interface StudioProvenanceRow { label: string; value: React.ReactNode; mono?: boolean; }
export interface StudioProvenanceProps {
  title?: string;
  /** The description that made it, word for word. */
  prompt?: string;
  /** Facts in plain words: service, when, who, cost, licence. */
  rows?: StudioProvenanceRow[];
  /** Puts the description back in the prompt to generate again. */
  onReuse?: () => void;
  actions?: React.ReactNode;
  className?: string;
}
export const StudioProvenance: React.FC<StudioProvenanceProps>;

export interface StudioStatusBarProps {
  /** Left: what is open and what Studio is doing now. Shrinks first when space is short. */
  leading?: React.ReactNode;
  /** Right: counts of problems, the connection, then a live number. Always visible. */
  trailing?: React.ReactNode;
  label?: string;
  className?: string;
  children?: React.ReactNode;
}
export interface StudioStatusBarItemProps {
  icon?: React.ReactNode;
  /** Colours the item and gives it the matching icon. Always pair it with words. */
  status?: 'success' | 'warning' | 'error';
  /** Makes the item a button that opens the place with the detail, such as Diagnostics. */
  onClick?: () => void;
  title?: string;
  /** For a number that changes, such as a frame rate. */
  mono?: boolean;
  className?: string;
  children?: React.ReactNode;
}
export const StudioStatusBar: React.FC<StudioStatusBarProps> & { Item: React.FC<StudioStatusBarItemProps> };

export interface StudioCardProps {
  title?: React.ReactNode;
  icon?: React.ReactNode;
  /** Short mono label after the title, such as "AI". */
  tag?: string;
  /** Small buttons at the right of the title. */
  actions?: React.ReactNode;
  /** Muted line under the content: when, who, a count. */
  footer?: React.ReactNode;
  /** Makes the whole card one button. Do not put other buttons inside it. */
  onClick?: () => void;
  selected?: boolean;
  /** Outlines the card. Say what is wrong in words inside it. */
  status?: 'warning' | 'error';
  className?: string;
  children?: React.ReactNode;
}
export const StudioCard: React.FC<StudioCardProps>;

export interface StudioMemorySnapshotAllocator {
  /** The allocator's name, in the game's own words: "Entities". */
  label: string;
  /** Bytes in use. */
  used: number;
  /** How many allocations. */
  count?: number;
}
export interface StudioMemorySnapshot {
  id: string;
  /** "Snapshot 1", or a name the person gave it. */
  name: string;
  /** Seconds since the game started. */
  at?: number;
  /** Bytes in use. */
  used: number;
  /** Bytes the game reserved from the operating system. */
  reserved?: number;
  /** How many allocations. */
  count?: number;
  allocators?: StudioMemorySnapshotAllocator[];
}
export interface StudioMemorySnapshotsProps {
  /** In the order they were taken. */
  snapshots: StudioMemorySnapshot[];
  /** Ids of the ticked snapshots, two at most. Leave out to let the component keep it. */
  selected?: string[];
  defaultSelected?: string[];
  onSelect?: (ids: string[]) => void;
  /** For the two ticked snapshots, in bytes: what is in both, what is only in the later one, and what is only in the earlier one. Leave out to show the table alone. */
  comparison?: { survived: number; added: number; freed: number };
  /** What to say when there are no snapshots. */
  emptyHint?: string;
  className?: string;
}
export const StudioMemorySnapshots: React.FC<StudioMemorySnapshotsProps>;

export interface StudioFrameProps {
  /** What is running: the game's or app's name, and the scene or screen if that helps. */
  title?: string;
  /** `live`: running now. `paused`: stopped on a frame, can resume. `captured`: a saved picture of one moment. `offline`: nothing is running. */
  state?: 'live' | 'paused' | 'captured' | 'offline';
  /** Short muted text after the state, such as "12:04:11". */
  stateNote?: string;
  /** Short mono facts, such as "1920 × 1080". */
  meta?: string;
  /** Buttons at the right of the bar: Pause, Capture. */
  actions?: React.ReactNode;
  /** Width divided by height of the picture. Default 16 / 9. */
  aspect?: number;
  /** Fill the space the parent gives and fit the picture inside it, with bars where it does not reach. Without it the frame is as wide as its parent and as tall as the picture needs. */
  fill?: boolean;
  /** Keys and the mouse are going to the game, not Studio. Draws the accent outline and says how to get them back. */
  active?: boolean;
  activeNote?: string;
  /** Drawn over the picture and never takes input, such as safe-area guides. */
  overlay?: React.ReactNode;
  /** Shown when `offline`. */
  emptyText?: string;
  emptyAction?: React.ReactNode;
  /** The picture: the engine's surface, an image, or a `StudioAnnotator` holding one. */
  children?: React.ReactNode;
  className?: string;
  style?: React.CSSProperties;
}
export const StudioFrame: React.FC<StudioFrameProps>;

export interface StudioMesh { vertices: Array<[number, number, number]>; faces: Array<[number, number, number]>; }
export interface StudioModelViewProps {
  /** The model's triangles. In Studio the engine draws the model; this is what the reference draws. */
  mesh: StudioMesh;
  /** Turn, in degrees. Leave out to let the view keep it. */
  rotation?: number;
  defaultRotation?: number;
  onRotate?: (degrees: number) => void;
  /** Draws the ground under it. */
  grounded?: boolean;
  /** 0 to 1: how much of the view it fills. */
  scale?: number;
  wireframe?: boolean;
  label?: string;
  /** Short mono fact, such as "1,240 triangles". */
  info?: string;
  actions?: React.ReactNode;
  height?: number;
  width?: number;
  /** A small still picture with no controls, for a list. */
  bare?: boolean;
  className?: string;
}
export const StudioModelView: React.FC<StudioModelViewProps>;

export interface StudioAssetTake extends StudioTake {
  /** The description that made this take, if it differs from the current one. */
  prompt?: string;
  /** Sound and music: the part to keep, in seconds. */
  trim?: [number, number];
  matched?: boolean;
  /** Music: the part that repeats, and named points. */
  loop?: [number, number];
  markers?: StudioWaveformMarker[];
  /** Model. */
  mesh?: StudioMesh;
  triangles?: number;
  /** Height in metres in the game. */
  size?: number;
  detail?: 'low' | 'medium' | 'high';
  grounded?: boolean;
}
export interface StudioAssetWorkflowProps {
  kind: 'sound' | 'music' | 'model';
  /** What the game needs, in the team's words: its name, the file it is saved as, and when it is used. */
  need?: { name: string; file?: string; use?: string };
  prompt?: string;
  onPromptChange?: (value: string) => void;
  /** Phrases offered under the description. Each kind has its own defaults. */
  suggestions?: string[];
  settings?: { length?: number; takes?: number; closeness?: number };
  onSettings?: (patch: { length?: number; takes?: number; closeness?: number }) => void;
  /** What Generate will spend, in plain words. */
  cost?: string;
  service?: string;
  error?: string;
  /** Set while takes are being made. */
  generating?: { done: number; total: number } | null;
  /** Called with null for new takes, or with a take's id for "More like this". */
  onGenerate?: (fromTakeId: string | null) => void;
  onCancel?: () => void;
  takes?: StudioAssetTake[];
  selected?: string;
  onSelect?: (id: string) => void;
  /** Keeping, trimming, matching loudness, resizing: every change to a take. */
  onTakeChange?: (id: string, patch: Partial<StudioAssetTake>) => void;
  onDiscard?: (id: string) => void;
  /** Sound and music. */
  playing?: string;
  position?: number;
  onPlay?: (id: string, options?: { loop?: boolean }) => void;
  onTrimSilence?: (id: string) => void;
  name?: string;
  onName?: (name: string) => void;
  /** Id of the take that is in the game. */
  added?: string | null;
  onAdd?: (id: string) => void;
  onRemove?: (id: string) => void;
  onTry?: (id: string) => void;
  /** For "How this was made". Without `licence` it reads "Not checked". */
  by?: string;
  takeCost?: string;
  licence?: string;
  onReuse?: () => void;
  className?: string;
}
export const StudioAssetWorkflow: React.FC<StudioAssetWorkflowProps>;
