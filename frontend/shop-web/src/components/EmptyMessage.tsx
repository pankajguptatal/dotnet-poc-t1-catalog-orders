import type { ReactNode } from 'react';
import { Icon, type IconName } from './Icon';

type EmptyMessageProps = {
  icon?: IconName;
  children: ReactNode;
};

/** For a request that worked but returned nothing. Children can say what to do next. */
export function EmptyMessage({ icon = 'search', children }: EmptyMessageProps) {
  return (
    <div className="message">
      <span className="message-icon">
        <Icon name={icon} size={32} />
      </span>
      {children}
    </div>
  );
}
