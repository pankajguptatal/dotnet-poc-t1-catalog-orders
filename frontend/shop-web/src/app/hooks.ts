import { useDispatch, useSelector } from 'react-redux';
import type { AppDispatch, RootState } from './store';

// The normal hooks, but already knowing our store's types. Always use these two in components.
export const useAppDispatch = useDispatch.withTypes<AppDispatch>();
export const useAppSelector = useSelector.withTypes<RootState>();
