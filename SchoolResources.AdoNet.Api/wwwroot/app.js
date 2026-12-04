'use strict';

angular.module('schoolResources', [])
    .factory('session', function () {
        return { token: null, role: null };
    })
    .factory('jwtInterceptor', ['session', function (session) {
        return {
            request: function (config) {
                if (session.token && /^\/api\/materials(?:\/|$)/.test(config.url)) {
                    config.headers = config.headers || {};
                    config.headers.Authorization = 'Bearer ' + session.token;
                }
                return config;
            }
        };
    }])
    .config(['$httpProvider', function ($httpProvider) {
        $httpProvider.interceptors.push('jwtInterceptor');
    }])
    .directive('materialsShortcut', ['$document', function ($document) {
        return {
            link: function (scope, element) {
                function focusSearch(event) {
                    if (!(event.ctrlKey || event.metaKey) || event.key.toLowerCase() !== 'k') return;
                    if ($document[0].querySelector('dialog[open]')) return;
                    event.preventDefault();
                    element[0].focus();
                }

                $document.on('keydown', focusSearch);
                scope.$on('$destroy', () => $document.off('keydown', focusSearch));
            }
        };
    }])
    .directive('shelfDialog', ['$timeout', function ($timeout) {
        return {
            link: function (scope, element, attrs) {
                const dialog = element[0];
                const opener = document.activeElement;
                const open = $timeout(() => dialog.showModal(), 0, false);

                element.on('cancel', function (event) {
                    event.preventDefault();
                    scope.$evalAsync(attrs.shelfDialog);
                });

                scope.$on('$destroy', function () {
                    $timeout.cancel(open);
                    if (dialog.open) dialog.close();
                    if (opener && opener.isConnected) opener.focus();
                });
            }
        };
    }])
    .controller('MaterialsPageController', ['$http', 'session', function ($http, session) {
        const page = this;
        const materialsUrl = '/api/materials';
        const compareText = new Intl.Collator(undefined, { sensitivity: 'base', numeric: true }).compare;

        page.session = session;
        page.roles = ['Student', 'Teacher'];
        page.materials = [];
        page.subjects = [];
        page.visible = [];
        page.sort = 'newest';
        page.listView = false;
        page.canEdit = () => session.role === 'Teacher';

        function messageFor(response, fallback) {
            const data = response.data || {};
            const violations = data.errors && Object.values(data.errors).flat();
            return data.message || (violations && violations[0]) || fallback;
        }

        function dateValue(date) {
            const twoDigits = number => String(number).padStart(2, '0');
            return [date.getFullYear(), twoDigits(date.getMonth() + 1), twoDigits(date.getDate())].join('-');
        }

        page.setMode = function (registering) {
            if (page.authBusy) return;
            page.registering = registering;
            page.credentials = { email: page.credentials?.email, role: 'Student' };
            page.showPassword = false;
            page.error = '';
            page.notice = '';
        };

        page.logout = function (message) {
            session.token = null;
            session.role = null;
            page.materials = [];
            page.visible = [];
            page.subjects = [];
            page.subject = null;
            page.query = '';
            page.sort = 'newest';
            page.listView = false;
            page.editor = null;
            page.deleteTarget = null;
            page.dialogError = '';
            page.loading = false;
            page.loadFailed = false;
            page.registering = false;
            page.credentials = { role: 'Student' };
            page.showPassword = false;
            page.notice = '';
            page.error = message || '';
        };

        page.applyFilters = function () {
            const query = (page.query || '').trim().toLowerCase();
            page.visible = page.materials.filter(function (item) {
                const matchesSubject = !page.subject || item.subject === page.subject;
                const matchesQuery = !query || [item.title, item.subject, item.description]
                    .some(value => value.toLowerCase().includes(query));
                return matchesSubject && matchesQuery;
            });

            if (page.sort === 'title') {
                page.visible.sort((left, right) => compareText(left.title, right.title));
            } else if (page.sort === 'subject') {
                page.visible.sort((left, right) => compareText(left.subject, right.subject)
                    || compareText(left.title, right.title));
            } else {
                page.visible.sort((left, right) => right.id - left.id);
            }
        };

        page.selectSubject = function (subject) {
            page.subject = subject;
            page.applyFilters();
        };

        page.clearQuery = function () {
            page.query = '';
            page.applyFilters();
        };

        page.clearFilters = function () {
            page.subject = null;
            page.query = '';
            page.applyFilters();
        };

        page.load = function () {
            const token = session.token;
            page.loading = true;
            page.loadFailed = false;
            page.error = '';

            return $http.get(materialsUrl).then(function (response) {
                if (session.token !== token) return;
                page.materials = response.data;
                page.subjects = Array.from(new Set(page.materials.map(item => item.subject))).sort(compareText);
                if (!page.subjects.includes(page.subject)) page.subject = null;
                page.applyFilters();
            }, function (response) {
                if (session.token !== token) return;
                if (response.status === 401) {
                    page.logout('Your session expired. Sign in again.');
                    return;
                }
                page.loadFailed = true;
            }).finally(function () {
                if (session.token === token) page.loading = false;
            });
        };

        page.authenticate = function () {
            if (page.authBusy) return;
            page.authBusy = true;
            page.notice = '';
            page.error = '';

            const credentials = page.credentials;
            const isRegistration = page.registering;
            const input = { email: credentials.email, password: credentials.password };
            if (isRegistration) {
                input.name = credentials.name;
                input.dateOfBirth = dateValue(credentials.dateOfBirth);
                input.role = credentials.role;
                if (input.role === 'Teacher') input.teacherCode = credentials.teacherCode;
            }

            return $http.post('/api/auth/' + (isRegistration ? 'register' : 'login'), input)
                .then(function (response) {
                    page.showPassword = false;
                    if (isRegistration) {
                        page.registering = false;
                        page.credentials = { email: input.email, role: 'Student' };
                        page.notice = 'Account created. Sign in to view your materials.';
                        return;
                    }
                    session.token = response.data.token;
                    session.role = response.data.role;
                    page.credentials = { role: 'Student' };
                    return page.load();
                }, function (response) {
                    const fallback = isRegistration ? 'Couldn’t create your account.' : 'Couldn’t sign in.';
                    page.error = messageFor(response, fallback);
                }).finally(function () {
                    page.authBusy = false;
                });
        };

        page.openEditor = function (item) {
            if (!page.canEdit() || page.saving) return;
            page.dialogError = '';
            page.editor = item ? angular.copy(item) : {};
        };

        page.openDelete = function (item) {
            if (!page.canEdit() || page.saving) return;
            page.dialogError = '';
            page.deleteTarget = item;
        };

        page.closeDialog = function () {
            if (page.saving) return;
            page.editor = null;
            page.deleteTarget = null;
            page.dialogError = '';
        };

        function writeMaterial(method, url, input, notice) {
            page.saving = true;
            page.dialogError = '';
            page.notice = '';
            return $http({ method, url, data: input }).then(function () {
                page.editor = null;
                page.deleteTarget = null;
                page.notice = notice;
                return page.load();
            }, function (response) {
                if (response.status === 401) {
                    page.logout('Your session expired. Sign in again.');
                } else {
                    page.dialogError = messageFor(response, 'Couldn’t save the change. Try again.');
                }
            }).finally(function () {
                page.saving = false;
            });
        }

        page.save = function () {
            if (!page.canEdit() || page.saving || !page.editor) return;
            const { id, title, subject, description } = page.editor;
            const input = { title, subject, description };
            return id
                ? writeMaterial('PUT', materialsUrl + '/' + id, input, 'Material updated.')
                : writeMaterial('POST', materialsUrl, input, 'Material added.');
        };

        page.remove = function () {
            if (!page.canEdit() || page.saving || !page.deleteTarget) return;
            return writeMaterial('DELETE', materialsUrl + '/' + page.deleteTarget.id, undefined, 'Material deleted.');
        };

        page.setMode(false);
    }]);
